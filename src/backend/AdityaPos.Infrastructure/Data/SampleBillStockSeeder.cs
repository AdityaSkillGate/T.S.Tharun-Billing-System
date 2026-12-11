using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Data;

/// <summary>
/// Idempotently seeds sample supplier bills, products/variants, purchase receipts,
/// and branch-isolated stock entries from the 12 reference bills uploaded for
/// T.S. Tharun Paints and UniTech Construction Chemicals.
/// </summary>
public static class SampleBillStockSeeder
{
    private sealed record BillItemSpec(
        string BrandName,
        string CategoryCode,
        string ProductName,
        string VariantName,
        string Sku,
        string Hsn,
        string UnitCode,
        decimal Quantity,
        decimal PurchaseUnitCostInclGst,
        decimal SellingPrice,
        decimal Mrp,
        decimal GstRatePct,
        string? Batch = null);

    private sealed record BillSpec(
        string ReceiptNumber,
        string SupplierInvoiceNumber,
        DateTime BillDateUtc,
        string BranchCode,
        string SupplierCode,
        string SupplierName,
        string? SupplierGstin,
        string SupplierPhone,
        string SupplierCity,
        string SupplierState,
        string Notes,
        List<BillItemSpec> Items);

    public static async Task SeedAsync(
        AppDbContext context,
        Tenant tenant,
        IReadOnlyCollection<Branch> branches,
        ILogger logger)
    {
        var branchMap = branches.ToDictionary(b => b.BranchCode, StringComparer.OrdinalIgnoreCase);

        // Ensure reference units exist
        var units = await EnsureUnitsAsync(context, tenant.Id);
        // Ensure reference categories exist
        var categories = await EnsureCategoriesAsync(context, tenant.Id);
        // Ensure tax rates exist
        var taxRates = await EnsureTaxRatesAsync(context, tenant.Id);

        var bills = BuildSampleBills();

        // Ensure brands referenced across bills exist
        var brandNames = bills.SelectMany(b => b.Items).Select(i => i.BrandName).Distinct(StringComparer.OrdinalIgnoreCase);
        var brands = await EnsureBrandsAsync(context, tenant.Id, brandNames);

        int importedReceipts = 0;
        int importedLines = 0;

        foreach (var bill in bills)
        {
            if (!branchMap.TryGetValue(bill.BranchCode, out var branch))
                continue;

            bool alreadySeeded = await context.PurchaseReceipts
                .AnyAsync(r => r.TenantId == tenant.Id && r.ReceiptNumber == bill.ReceiptNumber && !r.IsDeleted);
            if (alreadySeeded)
                continue;

            var supplier = await EnsureSupplierAsync(context, tenant.Id, bill);

            decimal subTotal = 0m;
            decimal taxTotal = 0m;
            decimal grandTotal = 0m;

            var receipt = new PurchaseReceipt
            {
                TenantId = tenant.Id,
                BranchId = branch.Id,
                SupplierId = supplier.Id,
                ReceiptNumber = bill.ReceiptNumber,
                SupplierInvoiceNumber = bill.SupplierInvoiceNumber,
                ReceiptDate = bill.BillDateUtc,
                Status = PurchaseReceiptStatus.Received,
                Notes = bill.Notes
            };

            context.PurchaseReceipts.Add(receipt);

            foreach (var spec in bill.Items)
            {
                var unit = units[spec.UnitCode];
                var category = categories[spec.CategoryCode];
                var brand = brands[spec.BrandName];
                var taxRate = taxRates[spec.GstRatePct];

                var variant = await context.ProductVariants
                    .Include(v => v.Product)
                    .FirstOrDefaultAsync(v => v.TenantId == tenant.Id && v.SKU == spec.Sku && !v.IsDeleted);

                if (variant == null)
                {
                    var prodCode = $"PRD-{spec.Sku}";
                    var product = await context.Products
                        .FirstOrDefaultAsync(p => p.TenantId == tenant.Id && p.Code == prodCode && !p.IsDeleted);

                    if (product == null)
                    {
                        product = new Product
                        {
                            TenantId = tenant.Id,
                            CategoryId = category.Id,
                            BrandId = brand.Id,
                            Name = spec.ProductName,
                            Code = prodCode,
                            HsnCode = spec.Hsn,
                            Description = $"{spec.BrandName} — {spec.ProductName} (Sample Bill Stock)",
                            IsActive = true
                        };
                        context.Products.Add(product);
                    }

                    variant = new ProductVariant
                    {
                        TenantId = tenant.Id,
                        ProductId = product.Id,
                        VariantName = spec.VariantName,
                        SKU = spec.Sku,
                        UnitId = unit.Id,
                        TaxRateId = taxRate.Id,
                        PurchasePrice = spec.PurchaseUnitCostInclGst,
                        SellingPrice = spec.SellingPrice,
                        MRP = spec.Mrp > 0 ? spec.Mrp : spec.SellingPrice,
                        WholesalePrice = decimal.Round(spec.SellingPrice * 0.94m, 2),
                        ReorderLevel = spec.Quantity >= 100 ? 20m : 5m,
                        IsActive = true
                    };
                    context.ProductVariants.Add(variant);
                }

                var lineTotal = decimal.Round(spec.Quantity * spec.PurchaseUnitCostInclGst, 2);
                var lineTaxable = spec.GstRatePct > 0
                    ? decimal.Round(lineTotal / (1m + spec.GstRatePct / 100m), 2)
                    : lineTotal;
                var lineTax = decimal.Round(lineTotal - lineTaxable, 2);

                subTotal += lineTaxable;
                taxTotal += lineTax;
                grandTotal += lineTotal;

                context.PurchaseReceiptItems.Add(new PurchaseReceiptItem
                {
                    TenantId = tenant.Id,
                    PurchaseReceiptId = receipt.Id,
                    ProductVariantId = variant.Id,
                    BatchNumber = spec.Batch,
                    ReceivedQuantity = spec.Quantity,
                    UnitCost = spec.PurchaseUnitCostInclGst,
                    TaxRateId = taxRate.Id,
                    TaxAmount = lineTax,
                    LineTotal = lineTotal
                });

                var branchStock = await context.BranchStocks.FirstOrDefaultAsync(bs =>
                    bs.TenantId == tenant.Id &&
                    bs.BranchId == branch.Id &&
                    bs.ProductVariantId == variant.Id &&
                    !bs.IsDeleted);

                decimal qtyBefore = branchStock?.CurrentStock ?? 0m;
                decimal qtyAfter = qtyBefore + spec.Quantity;

                if (branchStock == null)
                {
                    branchStock = new BranchStock
                    {
                        TenantId = tenant.Id,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        ProductId = variant.ProductId,
                        ProductVariantId = variant.Id,
                        CurrentStock = spec.Quantity,
                        MinStockLevel = variant.ReorderLevel,
                        MaxStockLevel = Math.Max(spec.Quantity * 2m, 50m),
                        ReorderPoint = variant.ReorderLevel,
                        LastStockMovementAt = bill.BillDateUtc
                    };
                    context.BranchStocks.Add(branchStock);
                }
                else
                {
                    branchStock.CurrentStock = qtyAfter;
                    branchStock.LastStockMovementAt = bill.BillDateUtc;
                }

                context.StockTransactions.Add(new StockTransaction
                {
                    TenantId = tenant.Id,
                    CompanyId = branch.CompanyId,
                    BranchId = branch.Id,
                    ProductId = variant.ProductId,
                    ProductVariantId = variant.Id,
                    TransactionType = StockTransactionType.PurchaseReceipt,
                    QuantityBefore = qtyBefore,
                    QuantityIn = spec.Quantity,
                    QuantityOut = 0m,
                    BalanceAfter = qtyAfter,
                    QuantityAfter = qtyAfter,
                    SourceDocumentType = "PurchaseReceipt",
                    SourceDocumentId = receipt.Id,
                    SourceDocumentNumber = bill.ReceiptNumber,
                    ReferenceDocument = bill.SupplierInvoiceNumber,
                    TransactionDate = bill.BillDateUtc,
                    Reason = $"Sample stock uploaded from {bill.SupplierName} bill {bill.SupplierInvoiceNumber}",
                    Notes = bill.Notes
                });

                importedLines++;
            }

            receipt.SubTotal = decimal.Round(subTotal, 2);
            receipt.TaxAmount = decimal.Round(taxTotal, 2);
            receipt.TotalAmount = decimal.Round(grandTotal, 2);

            await context.SaveChangesAsync();
            importedReceipts++;
        }

        if (importedReceipts > 0)
        {
            logger.LogInformation(
                "SampleBillStockSeeder imported {ReceiptCount} supplier bill receipts ({LineCount} SKU stock lines) across T.S. Tharun Paints and UniTech branches.",
                importedReceipts, importedLines);
        }
    }

    private static async Task<Dictionary<string, Unit>> EnsureUnitsAsync(AppDbContext context, Guid tenantId)
    {
        var specs = new (string Code, string Name, string Symbol, bool Decimals)[]
        {
            ("PCS", "Piece", "pc", false),
            ("KGS", "Kilogram", "kg", true),
            ("LTR", "Litre", "L", true),
            ("BAG", "Bag", "bag", false),
            ("PAC", "Pack", "pack", false),
            ("BOX", "Box", "box", false),
            ("CAR", "Carton", "ctn", false),
            ("PIL", "Pail", "pail", false)
        };

        var existing = await context.Units.Where(u => u.TenantId == tenantId && !u.IsDeleted).ToListAsync();
        var map = existing.ToDictionary(u => u.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var s in specs)
        {
            if (map.ContainsKey(s.Code)) continue;
            var u = new Unit
            {
                TenantId = tenantId,
                Code = s.Code,
                Name = s.Name,
                Symbol = s.Symbol,
                AllowDecimals = s.Decimals,
                DecimalPlaces = s.Decimals ? 2 : 0
            };
            context.Units.Add(u);
            map[s.Code] = u;
        }
        await context.SaveChangesAsync();
        return map;
    }

    private static async Task<Dictionary<string, Category>> EnsureCategoriesAsync(AppDbContext context, Guid tenantId)
    {
        var specs = new (string Code, string Name, string Desc)[]
        {
            ("CAT-CHEM", "Tile Adhesives & Chemicals", "Tile adhesives, bonding agents & concrete chemicals"),
            ("CAT-GROUT", "Tile Grouts & Epoxies", "Cementitious and epoxy tile grouts"),
            ("CAT-WPF", "Waterproofing", "Admixtures, SBR latex & waterproofing systems"),
            ("CAT-SAN", "Sanitaryware & Bath Fittings", "Showers, mixers, couplings, bib taps & hoses"),
            ("CAT-BEAD", "PVC Tile Beading & Profiles", "PVC tile beadings and edge trims"),
            ("CAT-ELEC", "Electrical Pipes & Fittings", "Conduit pipes, junction boxes, clamps & hardware tools"),
            ("CAT-LED", "LED Lighting & Fixtures", "Battens, spot lights, street & flood lights"),
            ("CAT-TANK", "Water Tanks", "Plastic storage water tanks"),
            ("CAT-TOOL", "Paint Brushes & Tools", "Paint brushes and application tools"),
            ("CAT-PUTTY", "Wall Putty & Thinners", "Wall putty bags and enamel thinners")
        };

        var existing = await context.Categories.Where(c => c.TenantId == tenantId && !c.IsDeleted).ToListAsync();
        var map = existing.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var s in specs)
        {
            if (map.ContainsKey(s.Code)) continue;
            var c = new Category { TenantId = tenantId, Code = s.Code, Name = s.Name, Description = s.Desc };
            context.Categories.Add(c);
            map[s.Code] = c;
        }
        await context.SaveChangesAsync();
        return map;
    }

    private static async Task<Dictionary<decimal, TaxRate>> EnsureTaxRatesAsync(AppDbContext context, Guid tenantId)
    {
        var existing = await context.TaxRates.Where(t => t.TenantId == tenantId && !t.IsDeleted).ToListAsync();
        var map = new Dictionary<decimal, TaxRate>();
        foreach (var tr in existing)
        {
            map[tr.RatePercentage] = tr;
        }

        if (!map.ContainsKey(18m))
        {
            var t18 = new TaxRate { TenantId = tenantId, Name = "GST 18%", RatePercentage = 18m, CgstRate = 9m, SgstRate = 9m, IgstRate = 18m };
            context.TaxRates.Add(t18);
            map[18m] = t18;
        }
        if (!map.ContainsKey(0m))
        {
            var t0 = new TaxRate { TenantId = tenantId, Name = "Exempt (0%)", RatePercentage = 0m, CgstRate = 0m, SgstRate = 0m, IgstRate = 0m };
            context.TaxRates.Add(t0);
            map[0m] = t0;
        }

        await context.SaveChangesAsync();
        return map;
    }

    private static async Task<Dictionary<string, Brand>> EnsureBrandsAsync(
        AppDbContext context,
        Guid tenantId,
        IEnumerable<string> names)
    {
        var existing = await context.Brands
            .IgnoreQueryFilters()
            .Where(b => b.TenantId == tenantId)
            .ToListAsync();
        var map = new Dictionary<string, Brand>(StringComparer.OrdinalIgnoreCase);
        var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var b in existing)
        {
            usedCodes.Add(b.Code);
            if (!b.IsDeleted && !map.ContainsKey(b.Name))
            {
                map[b.Name] = b;
            }
        }

        foreach (var name in names)
        {
            if (map.ContainsKey(name)) continue;

            var baseCode = new string(name.ToUpperInvariant().Where(char.IsLetterOrDigit).Take(8).ToArray());
            if (string.IsNullOrEmpty(baseCode)) baseCode = "BRAND";

            var code = baseCode;
            int suffix = 2;
            while (usedCodes.Contains(code))
            {
                code = $"{baseCode[..Math.Min(6, baseCode.Length)]}{suffix++}";
            }
            usedCodes.Add(code);

            var brand = new Brand
            {
                TenantId = tenantId,
                Name = name,
                Code = code,
                Description = $"{name} (Sample Bill Brand)"
            };
            context.Brands.Add(brand);
            map[name] = brand;
        }
        await context.SaveChangesAsync();
        return map;
    }

    private static async Task<Supplier> EnsureSupplierAsync(AppDbContext context, Guid tenantId, BillSpec bill)
    {
        var existing = await context.Suppliers
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Code == bill.SupplierCode && !s.IsDeleted);
        if (existing != null) return existing;

        var sup = new Supplier
        {
            TenantId = tenantId,
            Code = bill.SupplierCode,
            Name = bill.SupplierName,
            GSTIN = bill.SupplierGstin,
            Phone = bill.SupplierPhone,
            City = bill.SupplierCity,
            State = bill.SupplierState,
            CreditPeriodDays = 30,
            IsActive = true
        };
        context.Suppliers.Add(sup);
        return sup;
    }

    private static List<BillSpec> BuildSampleBills() => new()
    {
        // =========================================================================
        // COMPANY 1: UniTech Construction Chemicals (UT-MDU, UT-TNV, UT-SKL)
        // =========================================================================

        // Bill 1: Cera Chem -> UniTech Madurai (UT-MDU)
        new BillSpec(
            ReceiptNumber: "SAMPLE-UT-CERA-893",
            SupplierInvoiceNumber: "SALCB26-27/893",
            BillDateUtc: new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "UT-MDU",
            SupplierCode: "SUP-CERA",
            SupplierName: "Cera Chem Private Limited",
            SupplierGstin: "33AAACC1308C1ZM",
            SupplierPhone: "044-48684523",
            SupplierCity: "Coimbatore",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Cera Chem Tax Invoice SALCB26-27/893 (UniTech Construction Chemicals)",
            Items: new()
            {
                new("Cera Chem", "CAT-CHEM", "Cera Bond 25 Tile Adhesive", "Grey - 20 Kg Bag", "CERA-B25-20K", "38245090", "BAG", 500m, 189.74m, 230m, 250m, 18m, "C26112519WCS"),
                new("Cera Chem", "CAT-CHEM", "Cera Bond 26 Tile Adhesive", "Grey - 20 Kg Bag", "CERA-B26-20K", "38245090", "BAG", 300m, 240.72m, 290m, 320m, 18m, "C26112617WCS"),
                new("Cera Chem", "CAT-CHEM", "Cera Bond 27 Tile Adhesive", "Grey - 20 Kg Bag", "CERA-B27-20K", "38245090", "BAG", 300m, 296.77m, 360m, 390m, 18m, "C26112716WCS"),
                new("Cera Chem", "CAT-CHEM", "Cera Bond 28 Tile Adhesive", "Grey - 20 Kg Bag", "CERA-B28-20K", "38245090", "BAG", 200m, 379.96m, 460m, 500m, 18m, "C26112816WCS"),
                new("Cera Chem", "CAT-CHEM", "Cera Bond 27 Tile Adhesive", "Grey - 5 Kg Bag", "CERA-B27-5K", "38245090", "BAG", 100m, 85.55m, 105m, 115m, 18m, "C26112720WCS"),
                new("Cera Chem", "CAT-CHEM", "Cera Bond 27 Tile Adhesive", "Grey - 10 Kg Bag", "CERA-B27-10K", "38245090", "BAG", 50m, 164.02m, 200m, 220m, 18m, "C26112707NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 40 Tile Grout", "White - 1 Kg Pack", "CERA-F40-WHT-1K", "38244010", "PCS", 2000m, 37.31m, 45m, 55m, 18m, "C26114019NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 40 Tile Grout", "Black - 1 Kg Pack", "CERA-F40-BLK-1K", "38244010", "PCS", 600m, 37.31m, 45m, 55m, 18m, "C26114019NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 40 Tile Grout", "Ash Grey - 1 Kg Pack", "CERA-F40-AGY-1K", "38244010", "PCS", 600m, 37.31m, 45m, 55m, 18m, "C26114019NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 40 Tile Grout", "Ivory - 1 Kg Pack", "CERA-F40-IVR-1K", "38244010", "PCS", 1000m, 37.31m, 45m, 55m, 18m, "C26114019NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 45 Polymer Grout", "Ash Grey - 1 Kg Pack", "CERA-F45-AGY-1K", "38244010", "PCS", 400m, 44.84m, 55m, 65m, 18m, "C26114504NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 45 Polymer Grout", "Oxford Blue - 1 Kg Pack", "CERA-F45-OXB-1K", "38244010", "PCS", 200m, 44.84m, 55m, 65m, 18m, "C26114520NTS"),
                new("Cera Chem", "CAT-GROUT", "Cera Fil 45 Polymer Grout", "Alphine Blue - 1 Kg Pack", "CERA-F45-ALB-1K", "38244010", "PCS", 200m, 44.84m, 55m, 65m, 18m, "C26094523NTS")
            }),

        // Bill 2: MYK Laticrete -> UniTech Tirunelveli (UT-TNV)
        new BillSpec(
            ReceiptNumber: "SAMPLE-UT-MYK-9310295227",
            SupplierInvoiceNumber: "9310295227",
            BillDateUtc: new DateTime(2026, 09, 10, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "UT-TNV",
            SupplierCode: "SUP-MYK",
            SupplierName: "MYK Laticrete India Pvt. Ltd.",
            SupplierGstin: "33AAACL5557E1ZQ",
            SupplierPhone: "914068173100",
            SupplierCity: "Perundurai",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from MYK Laticrete Invoice 9310295227 (UniTech Tirunelveli)",
            Items: new()
            {
                new("MYK Laticrete", "CAT-CHEM", "MYK 303G Thinset Adhesive", "Grey - 20 Kg Bag", "10ADCC303G-20K", "32141000", "BAG", 330m, 212.70m, 260m, 290m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 654 Unsanded Grout", "Dusty Rose - 1 Kg Carton", "10GRCU654-1K", "32141000", "CAR", 2m, 429.14m, 520m, 580m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 203 Dzl Fllr Powder", "Amazon Red Gold - 0.83 Kg Pack", "10GRED203FP-0.83K", "32141000", "PAC", 20m, 306.53m, 370m, 410m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 623 Unsanded Grout", "Antique White - 1 Kg Carton", "10GRCU623-1K", "32141000", "CAR", 5m, 429.14m, 520m, 580m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 711 Filler Powder", "Inca Gold - 0.75 Kg Pack", "10GREE711-0.75K", "32141000", "PAC", 20m, 121.59m, 150m, 175m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 634 Unsanded Grout", "Sand Stone - 1 Kg Carton", "10GRCU634-1K", "32141000", "CAR", 5m, 429.14m, 520m, 580m, 18m),
                new("MYK Laticrete", "CAT-GROUT", "MYK 1488 SP100 Duo Epoxy", "Silver Shadow - 1 Kg Pail", "10GREK1488-1K", "32141000", "PIL", 6m, 689.67m, 830m, 920m, 18m),
                new("MYK Laticrete", "CAT-BEAD", "MYK Narrow Leveling Wedges", "Standard Carton (50 Nos)", "10ATLWLV3MD-50N", "39159090", "CAR", 10m, 940.02m, 1130m, 1250m, 18m)
            }),

        // Bill 3: ConSol Care / Fosroc -> UniTech Sankarankovil (UT-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-UT-CONSOL-2688",
            SupplierInvoiceNumber: "CSCBE/2688/26-27",
            BillDateUtc: new DateTime(2026, 11, 06, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "UT-SKL",
            SupplierCode: "SUP-CONSOL",
            SupplierName: "ConSol Care India Pvt. Ltd. (Fosroc)",
            SupplierGstin: "33AALCC2470Q1Z9",
            SupplierPhone: "7550001474",
            SupplierCity: "Madurai",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from ConSol Care / Fosroc Invoice CSCBE/2688/26-27 (UniTech Sankarankovil)",
            Items: new()
            {
                new("Fosroc", "CAT-WPF", "Conplast WL Xtra", "10 Litre Pack", "FSR-CPWL-10L", "38244090", "PAC", 5m, 981.76m, 1180m, 1300m, 18m),
                new("Fosroc", "CAT-WPF", "Conplast WL Xtra", "20 Litre Pack", "FSR-CPWL-20L", "38244090", "PAC", 5m, 1607.16m, 1930m, 2150m, 18m),
                new("Fosroc", "CAT-CHEM", "Lokfix P Anchoring Grout", "0.5 Litre Pack", "FSR-LKFP-05L", "38245090", "PAC", 60m, 341.02m, 410m, 450m, 18m),
                new("Fosroc", "CAT-CHEM", "Lokfix S Anchoring Grout", "0.5 Litre Pack", "FSR-LKFS-05L", "38245090", "PAC", 60m, 341.02m, 410m, 450m, 18m),
                new("Fosroc", "CAT-WPF", "Nitobond SBR Latex", "20 Litre Pack", "FSR-NTSBR-20L", "38244090", "PAC", 5m, 5222.68m, 6250m, 6900m, 18m),
                new("Fosroc", "CAT-WPF", "Nitobond SBR Latex Promo 11L", "2x5L + 1x1L Promo Pack", "FSR-NTSBR-11L", "38244090", "PAC", 5m, 3207.24m, 3850m, 4250m, 18m),
                new("Fosroc", "CAT-WPF", "Nitobond SBR Latex Promo 12L", "11x1L + 1x1L Promo Pack", "FSR-NTSBR-12L", "38244090", "PAC", 5m, 3922.32m, 4700m, 5200m, 18m),
                new("Fosroc", "CAT-WPF", "Renderoc Plug Waterproof", "1 Kg Pack", "FSR-RPLG-1K", "38245090", "PAC", 125m, 95.58m, 115m, 130m, 18m),
                new("Fosroc", "CAT-WPF", "Renderoc Plug Waterproof", "5 Kg Pack", "FSR-RPLG-5K", "38245090", "PAC", 20m, 398.84m, 480m, 530m, 18m)
            }),

        // Bill 4: Somany Ceramics -> UniTech Sankarankovil (UT-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-UT-SOMANY-226218057",
            SupplierInvoiceNumber: "226218057",
            BillDateUtc: new DateTime(2026, 09, 22, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "UT-SKL",
            SupplierCode: "SUP-SOMANY",
            SupplierName: "Somany Ceramics Limited",
            SupplierGstin: "06AAECS0763K1Z9",
            SupplierPhone: "01276-223320",
            SupplierCity: "Bahadurgarh",
            SupplierState: "Haryana",
            Notes: "Sample stock from Somany Ceramics Tax Invoice 226218057 (incl. promotional free units)",
            Items: new()
            {
                new("Somany", "CAT-SAN", "Olive Telephonic Shower", "Standard Piece", "272220330021", "39221000", "PCS", 18m, 700.92m, 890m, 990m, 18m),
                new("Somany", "CAT-SAN", "SS Shower Arm Sqr 300mm", "With Wall Bracket", "272220400081", "39221000", "PCS", 24m, 743.40m, 945m, 1050m, 18m),
                new("Somany", "CAT-SAN", "Click Clack Waste Coupling", "Brass Waste Coupling", "272150830011", "74199930", "PCS", 12m, 757.56m, 960m, 1070m, 18m),
                new("Somany", "CAT-SAN", "Echo Waste Coupling", "Fullthread Brass", "272150830031", "74199930", "PCS", 12m, 460.20m, 585m, 650m, 18m),
                new("Somany", "CAT-SAN", "PVC Hose Pipe 2 Feet", "Flexible 2 Ft", "272150050451", "39171010", "PCS", 120m, 92.04m, 117m, 130m, 18m),
                new("Somany", "CAT-SAN", "Slim Rain Shower Round 10\"", "10 Inch Round Overhead", "272220420011", "73249000", "PCS", 5m, 2931.12m, 3720m, 4140m, 18m),
                new("Somany", "CAT-SAN", "Slim Rain Shower Square 10\"", "10 Inch Square Overhead", "272220420061", "73249000", "PCS", 5m, 2541.72m, 3230m, 3590m, 18m),
                new("Somany", "CAT-SAN", "Slim Rain Shower Round 8\"", "8 Inch Round Overhead", "272220420051", "73249000", "PCS", 5m, 1515.12m, 1925m, 2140m, 18m),
                new("Somany", "CAT-SAN", "Slim Rain Shower Square 8\"", "8 Inch Square Overhead", "272220420101", "73249000", "PCS", 5m, 1430.16m, 1820m, 2020m, 18m)
            }),

        // Bill 5: Sri Anitha Plast -> UniTech Sankarankovil (UT-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-UT-SAP-1909",
            SupplierInvoiceNumber: "1909",
            BillDateUtc: new DateTime(2026, 09, 17, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "UT-SKL",
            SupplierCode: "SUP-ANITHA",
            SupplierName: "Sri Anitha Plast",
            SupplierGstin: "33COIPA5781A1ZD",
            SupplierPhone: "9789817853",
            SupplierCity: "Chennai",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Sri Anitha Plast Invoice 1909 (UniTech Sankarankovil)",
            Items: new()
            {
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "White - Piece", "SAP-PVC105-WHT", "39259090", "PCS", 4000m, 20.06m, 25m, 30m, 18m),
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "Brown - Piece", "SAP-PVC105-BRN", "39259090", "PCS", 400m, 20.06m, 25m, 30m, 18m),
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "Gray - Piece", "SAP-PVC105-GRY", "39259090", "PCS", 600m, 20.06m, 25m, 30m, 18m),
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "Black - Piece", "SAP-PVC105-BLK", "39259090", "PCS", 800m, 20.06m, 25m, 30m, 18m),
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "Light Brown - Piece", "SAP-PVC105-LBR", "39259090", "PCS", 200m, 20.06m, 25m, 30m, 18m),
                new("Sri Anitha Plast", "CAT-BEAD", "PVC Tile Beading 10.5mm", "Blue - Piece", "SAP-PVC105-BLU", "39259090", "PCS", 200m, 20.06m, 25m, 30m, 18m)
            }),

        // =========================================================================
        // COMPANY 2: T.S. Tharun Paints (TSTP-SKL)
        // =========================================================================

        // Bill 6: Spark Electricals -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-SPARK-3222",
            SupplierInvoiceNumber: "GST-3222",
            BillDateUtc: new DateTime(2026, 10, 31, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-SPARK",
            SupplierName: "Spark Electricals",
            SupplierGstin: "33ACSFS3774P1Z5",
            SupplierPhone: "9842138950",
            SupplierCity: "Tirunelveli",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Spark Electricals Invoice GST-3222 (T.S. Tharun Paints)",
            Items: new()
            {
                new("Spark / Finolex", "CAT-ELEC", "1\" Bend PVC", "Standard Piece", "SPK-BEND-1", "39174000", "PCS", 300m, 8.14m, 12m, 15m, 18m),
                new("Spark / Finolex", "CAT-ELEC", "3/4\" Bend PVC", "Standard Piece", "SPK-BEND-34", "39174000", "PCS", 200m, 6.14m, 10m, 12m, 18m),
                new("Finolex", "CAT-ELEC", "1\" HMS Conduit Pipe", "Finolex HMS", "FNLX-HMS-1", "39172390", "PCS", 50m, 102.00m, 125m, 140m, 18m),
                new("Finolex", "CAT-ELEC", "3/4\" HMS Conduit Pipe", "Finolex HMS", "FNLX-HMS-34", "39172390", "PCS", 100m, 68.00m, 85m, 95m, 18m),
                new("Finolex", "CAT-ELEC", "1\" 1.5MM PVC Pipe", "Finolex PVC", "FNLX-15MM-1", "39174000", "PCS", 50m, 74.00m, 92m, 105m, 18m),
                new("Finolex", "CAT-ELEC", "3/4\" 1.5MM PVC Pipe", "Finolex PVC", "FNLX-15MM-34", "39174000", "PCS", 100m, 48.00m, 60m, 70m, 18m),
                new("Spark Electricals", "CAT-ELEC", "1\" Junction Box PVC", "Standard Piece", "SPK-JUN-1", "39174000", "PCS", 250m, 15.60m, 22m, 25m, 18m),
                new("Spark Electricals", "CAT-ELEC", "3/4\" Junction Box PVC", "Standard Piece", "SPK-JUN-34", "39174000", "PCS", 200m, 13.57m, 18m, 22m, 18m),
                new("Spark Electricals", "CAT-ELEC", "1\" Depth Box PVC", "Standard Piece", "SPK-DEPTH-1", "39174000", "PCS", 200m, 19.00m, 25m, 30m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Spot Light Box", "PVC Housing", "SPK-SPOTBOX", "94051090", "PCS", 20m, 31.86m, 42m, 50m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Fan Metal Box Heavy", "Heavy Duty", "SPK-FANBOX-HVY", "85381090", "PCS", 20m, 122.72m, 155m, 175m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Fan Hook Heavy", "Standard Piece", "SPK-FANHOOK", "59100090", "PCS", 20m, 58.45m, 75m, 85m, 18m),
                new("Spark Electricals", "CAT-ELEC", "1\" PVC L-Bow", "Standard Piece", "SPK-LBOW-1", "39174000", "PCS", 50m, 3.54m, 6m, 8m, 18m),
                new("Spark Electricals", "CAT-ELEC", "1\" PVC Tee", "Standard Piece", "SPK-TEE-1", "39174000", "PCS", 30m, 5.66m, 8m, 10m, 18m),
                new("Spark Electricals", "CAT-ELEC", "3/4\" PVC L-Bow", "Standard Piece", "SPK-LBOW-34", "39174000", "PCS", 50m, 2.60m, 5m, 6m, 18m),
                new("Spark Electricals", "CAT-ELEC", "3/4\" PVC Tee", "Standard Piece", "SPK-TEE-34", "39174000", "PCS", 30m, 4.96m, 7m, 9m, 18m),
                new("Spark Electricals", "CAT-ELEC", "3/4\" Pipe Clamp", "PVC/Metal Clamp", "SPK-CLAMP-34", "84249000", "PCS", 240m, 2.19m, 4m, 5m, 18m),
                new("Spark Electricals", "CAT-ELEC", "1\" Pipe Clamp", "PVC/Metal Clamp", "SPK-CLAMP-1", "84249000", "PCS", 240m, 2.77m, 5m, 6m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Wall Cutter Blade 5\"", "5 Inch", "SPK-WALLCUT-5", "82023900", "PCS", 10m, 139.24m, 175m, 195m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Hacksaw Blade 1\"", "Standard Piece", "SPK-HACK-1", "82029990", "PCS", 50m, 11.51m, 16m, 20m, 18m),
                new("Spark Electricals", "CAT-ELEC", "Hacksaw Blade 1/2\"", "Standard Piece", "SPK-HACK-12", "82029990", "PCS", 100m, 9.00m, 13m, 16m, 18m),
                new("Miller", "CAT-ELEC", "Dummy Sheet 4M Miller", "Modular Blank", "MLR-DUM-4M", "85389000", "PCS", 10m, 37.76m, 50m, 60m, 18m),
                new("Miller", "CAT-ELEC", "Dummy Sheet 12M Miller", "Modular Blank", "MLR-DUM-12M", "85389000", "PCS", 10m, 64.31m, 85m, 95m, 18m),
                new("Miller", "CAT-ELEC", "Dummy Sheet 6M Miller 8x4", "Modular Blank", "MLR-DUM-6M", "85389000", "PCS", 10m, 47.02m, 62m, 70m, 18m),
                new("Miller", "CAT-ELEC", "Dummy Sheet 8M Miller", "Modular Blank", "MLR-DUM-8M", "85389000", "PCS", 10m, 57.41m, 75m, 85m, 18m)
            }),

        // Bill 7: Srinivasa Agencies -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-SRINI-2472",
            SupplierInvoiceNumber: "GST-2472",
            BillDateUtc: new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-SRINIVASA",
            SupplierName: "Srinivasa Agencies",
            SupplierGstin: "33BPEPS7182H1ZL",
            SupplierPhone: "8012538950",
            SupplierCity: "Tirunelveli",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Srinivasa Agencies Invoice GST-2472 (T.S. Tharun Paints)",
            Items: new()
            {
                new("Astro / AV", "CAT-LED", "22W LED Batten Astro Sleek", "White", "AV-BAT-22W", "94054090", "PCS", 300m, 95.00m, 125m, 150m, 18m),
                new("Astro / AV", "CAT-LED", "36W LED Batten Astro", "White", "AV-BAT-36W", "94054010", "PCS", 60m, 275.00m, 345m, 395m, 18m),
                new("Vantage / AV", "CAT-LED", "7W Spot Light Vantage", "Blue (L-063 BL)", "AV-SPT-7W-BL", "94054090", "PCS", 50m, 75.00m, 95m, 120m, 18m),
                new("Vantage / AV", "CAT-LED", "7W Spot Light Vantage", "Green (L-063 GR)", "AV-SPT-7W-GR", "94054090", "PCS", 50m, 75.00m, 95m, 120m, 18m),
                new("Vantage / AV", "CAT-LED", "7W Spot Light Vantage", "Pink (L-063 PK)", "AV-SPT-7W-PK", "94054090", "PCS", 50m, 75.00m, 95m, 120m, 18m),
                new("Vantage / AV", "CAT-LED", "7W Spot Light Vantage", "White (L-063 WH)", "AV-SPT-7W-WH", "94054090", "PCS", 50m, 75.00m, 95m, 120m, 18m),
                new("Vantage / AV", "CAT-LED", "7W Spot Light Vantage", "Warm White (L-063 WWH)", "AV-SPT-7W-WWH", "94054090", "PCS", 100m, 75.00m, 95m, 120m, 18m),
                new("Avatar / AV", "CAT-LED", "24W Street Light Avatar", "White (L-058)", "AV-STR-24W", "94054090", "PCS", 40m, 506.00m, 640m, 750m, 18m),
                new("Avatar / AV", "CAT-LED", "36W Street Light Avatar", "White (L-058 36W)", "AV-STR-36W", "94054090", "PCS", 40m, 630.00m, 790m, 920m, 18m),
                new("Nova / AV", "CAT-LED", "50W Street Light Nova", "White (L-059 50W)", "AV-STR-50W", "94054090", "PCS", 20m, 680.00m, 850m, 990m, 18m),
                new("Aristo / AV", "CAT-LED", "30W Flood Light Aristo", "White", "AV-FLD-30W", "94054090", "PCS", 10m, 745.00m, 930m, 1100m, 18m),
                new("Amaze / AV", "CAT-LED", "10W Outdoor Light Amaze", "Warm White (L-051-10)", "AV-OUT-10W", "94054900", "PCS", 12m, 330.00m, 420m, 490m, 18m),
                new("A-Pro / AV", "CAT-LED", "50W Flood Light A-Pro", "White (L-046 50W)", "AV-FLD-50W", "94054900", "PCS", 6m, 790.00m, 990m, 1150m, 18m),
                new("AV Lighting", "CAT-LED", "0.5W Night Lamp", "Blue", "AV-LMP-05-BL", "94054090", "PCS", 18m, 25.00m, 35m, 45m, 18m),
                new("AV Lighting", "CAT-LED", "0.5W Night Lamp", "White", "AV-LMP-05-WH", "94054090", "PCS", 18m, 25.00m, 35m, 45m, 18m)
            }),

        // Bill 8: PS4 Traders -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-PS4-679",
            SupplierInvoiceNumber: "JKL/679/26-27",
            BillDateUtc: new DateTime(2026, 10, 31, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-PS4",
            SupplierName: "PS4 Traders",
            SupplierGstin: "33ABGFP8437M1ZQ",
            SupplierPhone: "9994027907",
            SupplierCity: "Tirunelveli",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from PS4 Traders Invoice JKL/679/26-27 (T.S. Tharun Paints)",
            Items: new()
            {
                new("PS4 Sanitary", "CAT-SAN", "Wall Mixer CO 013", "Standard Brass", "PS4-WM-CO013", "39172190", "PCS", 3m, 987.05m, 1250m, 1450m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "Water Tank Filter WT001", "1.25 Inch", "PS4-WTF-125", "39172190", "PCS", 3m, 856.04m, 1090m, 1250m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "Sink Coupler AS 012", "Standard Piece", "PS4-SC-AS012", "74182000", "PCS", 5m, 133.01m, 175m, 210m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "1\" Foot Valve -M (V009)", "1 Inch", "PS4-FV-1", "39172190", "PCS", 4m, 74.01m, 98m, 120m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "3/4\" Foot Valve -M (V009)", "3/4 Inch", "PS4-FV-34", "39172390", "PCS", 4m, 70.01m, 92m, 110m, 18m),
                new("Honey Sanitary", "CAT-SAN", "Rain Shower 6\" Ivory", "With Honey S004", "PS4-RS-6IVR", "39229000", "PCS", 5m, 489.05m, 620m, 720m, 18m),
                new("Honey Sanitary", "CAT-SAN", "Rain Shower 5\" Ivory", "With Honey S004", "PS4-RS-5IVR", "39229000", "PCS", 5m, 732.78m, 920m, 1050m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "Bib Tap Squaro (SQ001)", "Square Handle", "PS4-BT-SQ001", "39172190", "PCS", 10m, 104.50m, 135m, 160m, 18m),
                new("PS4 Sanitary", "CAT-SAN", "Bib Tap T Small", "Short Body", "PS4-BT-TSML", "39172190", "PCS", 10m, 78.01m, 105m, 125m, 18m)
            }),

        // Bill 9: MKS Electricals -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-MKS-E3591",
            SupplierInvoiceNumber: "E 3591",
            BillDateUtc: new DateTime(2026, 11, 17, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-MKS",
            SupplierName: "MKS Electricals",
            SupplierGstin: "33AALFM0874H1Z8",
            SupplierPhone: "9443383362",
            SupplierCity: "Tirunelveli",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from MKS Electricals Invoice E 3591 (T.S. Tharun Paints)",
            Items: new()
            {
                new("Ashirvad", "CAT-TANK", "Ashirvad Water Tank 500L", "White - Standard", "ASH-WT-500L", "39251000", "PCS", 1m, 4250.00m, 4950m, 5400m, 18m),
                new("Ashirvad", "CAT-TANK", "Ashirvad Water Tank 700L", "White - Standard", "ASH-WT-700L", "39251000", "PCS", 1m, 5950.00m, 6900m, 7500m, 18m),
                new("Ashirvad", "CAT-TANK", "Ashirvad Water Tank 1000L", "White - Standard", "ASH-WT-1000L", "39251000", "PCS", 1m, 8500.00m, 9800m, 10600m, 18m),
                new("Ashirvad", "CAT-TANK", "Ashirvad Suddh Water Tank 1000L", "Suddh Hygiene Series", "ASH-WTSUD-1000L", "39251000", "PCS", 1m, 6750.00m, 7850m, 8500m, 18m),
                new("Ashirvad", "CAT-TANK", "Ashirvad 4-Layer Water Tank 1000L", "White - 4 Layer Insulated", "ASH-WT4L-1000L", "39251000", "PCS", 2m, 9500.00m, 10950m, 11800m, 18m)
            }),

        // Bill 10: Suhi Brush Company -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-SUHI-1398",
            SupplierInvoiceNumber: "INV/26-27/1398",
            BillDateUtc: new DateTime(2026, 09, 25, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-SUHI",
            SupplierName: "Suhi Brush Company",
            SupplierGstin: "33ANYPA9330Q1ZB",
            SupplierPhone: "9578351165",
            SupplierCity: "Kovilpatti",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Suhi Brush Company Invoice INV/26-27/1398 (T.S. Tharun Paints)",
            Items: new()
            {
                new("Suhi Brush", "CAT-TOOL", "Set Brush / Banner Set", "1 Pocket Pack", "SUHI-BANNER-PKT", "96034010", "PAC", 10m, 145.00m, 180m, 200m, 18m),
                new("Suhi Brush", "CAT-TOOL", "Kiruba 4\" Milkwhite Brush Box", "1 x 16 Pcs Box", "SUHI-KRB4-MW-BX", "96039000", "BOX", 1m, 1520.00m, 1880m, 2050m, 18m),
                new("Suhi Brush", "CAT-TOOL", "Kiruba 2.5\" Normal Brush Box", "1 x 20 Pcs Box", "SUHI-KRB25-BX", "96039000", "BOX", 1m, 540.00m, 680m, 750m, 18m),
                new("Suhi Brush", "CAT-TOOL", "Renu 1\" Brush (Kiruba)", "Single Piece", "SUHI-RENU-1IN", "96034010", "PCS", 30m, 11.00m, 15m, 18m, 18m),
                new("Suhi Brush", "CAT-TOOL", "Kiruba 2\" Normal Brush Box", "1 x 30 Pcs Box", "SUHI-KRB2-BX", "96039000", "BOX", 1m, 660.00m, 820m, 900m, 18m),
                new("Suhi Brush", "CAT-TOOL", "Kiruba 4\" Normal Brush Double Box", "1 x 12 Pcs Box", "SUHI-KRB4-DBL-BX", "96039000", "BOX", 3m, 900.00m, 1120m, 1250m, 18m)
            }),

        // Bill 11: Asian Paints Limited -> T.S. Tharun Paints Sankarankovil (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-ASIAN-7832",
            SupplierInvoiceNumber: "TN2601887832",
            BillDateUtc: new DateTime(2026, 11, 18, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-ASIAN-PUTTY",
            SupplierName: "Asian Paints Limited",
            SupplierGstin: "33AAACA3622K1Z2",
            SupplierPhone: "022-62188000",
            SupplierCity: "Tirunelveli",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from Asian Paints Invoice TN2601887832 (T.S. Tharun Paints)",
            Items: new()
            {
                new("Asian Paints", "CAT-PUTTY", "Trucare Wall Putty", "White - 40 Kg Bag", "APL-TRUCARE-WP40", "32141000", "BAG", 50m, 923.70m, 1050m, 1150m, 18m, "00790908340")
            }),

        // Bill 12: SAP Hardwares & Plywood -> T.S. Tharun Paints (Tharun Traders) (TSTP-SKL)
        new BillSpec(
            ReceiptNumber: "SAMPLE-TSTP-SAP-286",
            SupplierInvoiceNumber: "286",
            BillDateUtc: new DateTime(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc),
            BranchCode: "TSTP-SKL",
            SupplierCode: "SUP-SAP",
            SupplierName: "SAP Hardwares & Plywood",
            SupplierGstin: null,
            SupplierPhone: "7418277565",
            SupplierCity: "Sankarankovil",
            SupplierState: "Tamil Nadu",
            Notes: "Sample stock from SAP Hardwares & Plywood Bill No. 286 (Tharun Traders / T.S. Tharun Paints)",
            Items: new()
            {
                new("Tharun / SAP", "CAT-PUTTY", "Enamel Thinner 1 Litre", "1 Litre Bottle", "THN-ENM-1L", "38140010", "PCS", 105m, 80.00m, 105m, 120m, 18m),
                new("Tharun / SAP", "CAT-PUTTY", "Enamel Thinner 500ml", "500ml Bottle", "THN-ENM-500ML", "38140010", "PCS", 168m, 42.00m, 55m, 65m, 18m)
            })
    };
}
