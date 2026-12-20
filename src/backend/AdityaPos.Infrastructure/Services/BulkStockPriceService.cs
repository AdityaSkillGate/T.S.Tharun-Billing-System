using System.Data;
using System.Globalization;
using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using ExcelDataReader;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class BulkStockPriceService
{
    private readonly AppDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentTenantService _currentTenantService;

    static BulkStockPriceService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public BulkStockPriceService(
        AppDbContext context,
        IInventoryService inventoryService,
        ICurrentTenantService currentTenantService)
    {
        _context = context;
        _inventoryService = inventoryService;
        _currentTenantService = currentTenantService;
    }

    public async Task<(byte[] Bytes, string ContentType, string FileName)> ExportAsync(
        Guid? branchId,
        Guid? companyId,
        string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required.");

        var branchQuery = _context.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.IsActive && !b.IsDeleted);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.Id == branchId.Value);

        var branches = await branchQuery.OrderBy(b => b.BranchCode).ToListAsync(cancellationToken);
        var branchIds = branches.Select(b => b.Id).ToList();

        var variants = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product!)
                .ThenInclude(p => p.Category)
            .Include(v => v.Product!)
                .ThenInclude(p => p.Brand)
            .Include(v => v.Unit)
            .Include(v => v.TaxRate)
            .Where(v => v.TenantId == tenantId && v.IsActive && !v.IsDeleted
                        && v.Product != null && v.Product.IsActive && !v.Product.IsDeleted)
            .OrderBy(v => v.Product!.Category!.Name)
            .ThenBy(v => v.Product!.Name)
            .ThenBy(v => v.VariantName)
            .ToListAsync(cancellationToken);

        var stockMap = await _context.BranchStocks
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && branchIds.Contains(s.BranchId))
            .ToDictionaryAsync(s => (s.BranchId, s.ProductVariantId), s => s.CurrentStock, cancellationToken);

        var headers = new[]
        {
            "Branch Code",
            "Branch Name",
            "SKU",
            "Product Name",
            "Alias Name",
            "Category",
            "Brand",
            "Variant",
            "Unit",
            "GST %",
            "Current Qty",
            "New Qty",
            "Purchase / Unit Price",
            "Selling Price",
            "New Selling Price",
            "MRP",
            "GST Mode (Inclusive/Exclusive)"
        };

        var rows = new List<string[]> { headers };

        foreach (var br in branches)
        {
            foreach (var v in variants)
            {
                stockMap.TryGetValue((br.Id, v.Id), out var currentQty);
                var gstRate = v.TaxRate?.RatePercentage ?? 0m;
                rows.Add(new[]
                {
                    br.BranchCode,
                    br.Name,
                    v.SKU,
                    v.Product?.Name ?? string.Empty,
                    v.Product?.AliasName ?? string.Empty,
                    v.Product?.Category?.Name ?? string.Empty,
                    v.Product?.Brand?.Name ?? string.Empty,
                    v.VariantName,
                    v.Unit?.Symbol ?? v.Unit?.Name ?? string.Empty,
                    gstRate.ToString("0.##", CultureInfo.InvariantCulture),
                    currentQty.ToString("0.##", CultureInfo.InvariantCulture),
                    string.Empty, // New Qty — customer fills only what they want to change
                    v.PurchasePrice.ToString("0.00", CultureInfo.InvariantCulture),
                    v.SellingPrice.ToString("0.00", CultureInfo.InvariantCulture),
                    string.Empty, // New Selling Price — customer fills only what they want to change
                    v.MRP.ToString("0.00", CultureInfo.InvariantCulture),
                    "Inclusive"
                });
            }
        }

        var scopeLabel = branches.Count == 1 ? branches[0].BranchCode : "ALL-BRANCHES";
        var isCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);

        if (isCsv)
        {
            return (
                OpenXmlSpreadsheetBuilder.BuildCsv(rows),
                "text/csv; charset=utf-8",
                $"products-bulk-qty-price-{scopeLabel}-{DateTime.Now:yyyyMMdd}.csv"
            );
        }

        var numericCols = new HashSet<int> { 9, 10, 11, 12, 13, 14, 15 };
        var colWidths = new[] { 14, 24, 20, 34, 20, 22, 18, 22, 10, 9, 13, 13, 18, 15, 18, 13, 28 };
        var xlsxBytes = OpenXmlSpreadsheetBuilder.BuildXlsx("Products Qty & Price", rows, numericCols, colWidths);

        return (
            xlsxBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"products-bulk-qty-price-{scopeLabel}-{DateTime.Now:yyyyMMdd}.xlsx"
        );
    }

    public async Task<BulkStockPriceImportResultDto> ImportAsync(
        Stream fileStream,
        string fileName,
        Guid? defaultBranchId,
        string defaultGstMode,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required.");

        var result = new BulkStockPriceImportResultDto();
        var isCsv = fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);

        DataTable table;
        using (var reader = isCsv
            ? ExcelReaderFactory.CreateCsvReader(fileStream)
            : ExcelReaderFactory.CreateReader(fileStream))
        {
            var ds = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            });
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                result.SummaryMessage = "The uploaded file contains no data rows.";
                return result;
            }
            table = ds.Tables[0];
        }

        // Normalize header lookup so client-edited sheets with minimal columns (e.g. just SKU, Qty, Selling Price) work!
        var colMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < table.Columns.Count; i++)
        {
            var norm = NormalizeHeader(table.Columns[i].ColumnName);
            if (!colMap.ContainsKey(norm)) colMap[norm] = i;
        }

        int? skuIdx = FindCol(colMap, "sku", "skucode", "itemcode", "productsku");
        int? productNameIdx = FindCol(colMap, "productname", "product", "itemname", "name", "title", "description");
        if (!skuIdx.HasValue && !productNameIdx.HasValue)
        {
            result.Errors.Add("Missing required 'SKU' or 'Product Name' column. Please export the template first or include SKU / Product Name.");
            result.ErrorCount = 1;
            result.SummaryMessage = "Import aborted: missing SKU and Product Name columns.";
            return result;
        }

        int? branchCodeIdx = FindCol(colMap, "branchcode", "branch", "storecode");
        int? aliasIdx = FindCol(colMap, "aliasname", "alias", "shortname", "localname");
        int? categoryIdx = FindCol(colMap, "category", "categoryname");
        int? brandIdx = FindCol(colMap, "brand", "brandname");
        int? variantNameIdx = FindCol(colMap, "variant", "variantname", "size", "packsize", "pack");
        int? unitIdx = FindCol(colMap, "unit", "unitname", "uom", "unitsymbol");
        int? gstRateIdx = FindCol(colMap, "gst", "gstpercent", "gstrate", "taxrate", "tax", "gstpercentage");
        int? hsnIdx = FindCol(colMap, "hsn", "hsncode");
        int? currentQtyIdx = FindCol(colMap, "currentqty", "qty", "quantity", "stock", "stockqty");
        int? newQtyIdx = FindCol(colMap, "newqty", "updatedqty", "updateqty", "newquantity");
        int? sellingIdx = FindCol(colMap, "sellingprice", "sellprice", "rate", "price");
        int? newSellingIdx = FindCol(colMap, "newsellingprice", "updatedsellingprice", "updatesellingprice", "newrate", "newprice");
        int? purchaseIdx = FindCol(colMap, "purchaseunitprice", "purchaseprice", "unitprice", "cost", "costprice", "newpurchaseprice");
        int? mrpIdx = FindCol(colMap, "mrp", "newmrp");
        int? gstModeIdx = FindCol(colMap, "gstmodeinclusiveexclusive", "gstmode", "taxmode", "gstinclusive", "includegst");

        var branches = await _context.Branches
            .Where(b => b.TenantId == tenantId && !b.IsDeleted)
            .ToListAsync(cancellationToken);
        var branchByCode = branches
            .GroupBy(b => b.BranchCode.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var branchByName = branches
            .GroupBy(b => b.Name.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var branchById = branches.ToDictionary(b => b.Id);

        // Preload master catalogue data so new products can be created cleanly without extra round-trips
        var categories = await _context.Categories.Where(c => c.TenantId == tenantId && !c.IsDeleted).ToListAsync(cancellationToken);
        var categoryByName = categories
            .GroupBy(c => c.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var brands = await _context.Brands.Where(b => b.TenantId == tenantId && !b.IsDeleted).ToListAsync(cancellationToken);
        var brandByName = brands
            .GroupBy(b => b.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var units = await _context.Units.Where(u => u.TenantId == tenantId && !u.IsDeleted).ToListAsync(cancellationToken);
        var taxRates = await _context.TaxRates.Where(t => t.TenantId == tenantId && !t.IsDeleted).ToListAsync(cancellationToken);

        var products = await _context.Products
            .Where(p => p.TenantId == tenantId && !p.IsDeleted)
            .ToListAsync(cancellationToken);
        var productByName = products
            .GroupBy(p => p.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var productCodes = new HashSet<string>(products.Select(p => p.Code.ToUpperInvariant()));

        var variants = await _context.ProductVariants
            .Include(v => v.TaxRate)
            .Include(v => v.Product)
            .Where(v => v.TenantId == tenantId && !v.IsDeleted)
            .ToListAsync(cancellationToken);
        var variantBySku = variants
            .GroupBy(v => v.SKU.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var variantByProdAndVarName = variants
            .Where(v => v.Product != null)
            .GroupBy(v => $"{v.Product!.Name.Trim().ToLowerInvariant()}||{v.VariantName.Trim().ToLowerInvariant()}")
            .ToDictionary(g => g.Key, g => g.First());

        var stockMap = await _context.BranchStocks
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => (s.BranchId, s.ProductVariantId), s => s.CurrentStock, cancellationToken);

        var adjustmentsByBranch = new Dictionary<Guid, StockAdjustment>();
        var pricesModified = false;

        for (int r = 0; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];
            var rowNum = r + 2; // Excel row number (header is 1)
            result.TotalRows++;

            var sku = ReadCell(row, skuIdx).Trim().ToUpperInvariant();
            var productName = ReadCell(row, productNameIdx).Trim();
            var variantName = ReadCell(row, variantNameIdx).Trim();
            if (string.IsNullOrWhiteSpace(sku) && string.IsNullOrWhiteSpace(productName))
            {
                result.SkippedRowsCount++;
                continue;
            }

            // Determine row GST mode
            var rowGstRaw = ReadCell(row, gstModeIdx).Trim();
            var isExclusive = string.IsNullOrWhiteSpace(rowGstRaw)
                ? string.Equals(defaultGstMode, "Exclusive", StringComparison.OrdinalIgnoreCase)
                : rowGstRaw.StartsWith("ex", StringComparison.OrdinalIgnoreCase) || rowGstRaw.Contains("non", StringComparison.OrdinalIgnoreCase);

            // Try matching existing variant by SKU first, then by ProductName + VariantName
            ProductVariant? variant = null;
            if (!string.IsNullOrWhiteSpace(sku))
                variantBySku.TryGetValue(sku, out variant);

            if (variant == null && !string.IsNullOrWhiteSpace(productName))
            {
                var lookupVarName = string.IsNullOrWhiteSpace(variantName) ? "standard" : variantName.ToLowerInvariant();
                variantByProdAndVarName.TryGetValue($"{productName.ToLowerInvariant()}||{lookupVarName}", out variant);
            }

            bool isNewVariant = false;
            decimal parsedGstInput = 18m;
            if (TryParseDecimal(ReadCell(row, gstRateIdx), out var gstVal) && gstVal >= 0 && gstVal <= 100)
                parsedGstInput = gstVal;

            // If variant does NOT exist yet AND we have a Product Name -> CREATE CENTRALIZED PRODUCT & VARIANT!
            if (variant == null)
            {
                if (string.IsNullOrWhiteSpace(productName))
                {
                    result.ErrorCount++;
                    result.Errors.Add($"Row {rowNum}: SKU '{sku}' not found and 'Product Name' is blank, so it cannot be created.");
                    continue;
                }

                // 1. Resolve or create Category
                var catName = ReadCell(row, categoryIdx).Trim();
                if (string.IsNullOrWhiteSpace(catName)) catName = "General";
                if (!categoryByName.TryGetValue(catName.ToLowerInvariant(), out var category))
                {
                    var catCode = BuildShortCode(catName, "CAT");
                    while (categories.Any(c => string.Equals(c.Code, catCode, StringComparison.OrdinalIgnoreCase)))
                        catCode = $"{catCode[..Math.Min(catCode.Length, 7)]}{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";

                    category = new Category
                    {
                        TenantId = tenantId,
                        Name = catName,
                        Code = catCode,
                        IsActive = true
                    };
                    _context.Categories.Add(category);
                    categories.Add(category);
                    categoryByName[catName.ToLowerInvariant()] = category;
                }

                // 2. Resolve or create Brand (optional)
                Brand? brand = null;
                var brandName = ReadCell(row, brandIdx).Trim();
                if (!string.IsNullOrWhiteSpace(brandName))
                {
                    if (!brandByName.TryGetValue(brandName.ToLowerInvariant(), out brand))
                    {
                        var brCode = BuildShortCode(brandName, "BRD");
                        while (brands.Any(b => string.Equals(b.Code, brCode, StringComparison.OrdinalIgnoreCase)))
                            brCode = $"{brCode[..Math.Min(brCode.Length, 7)]}{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";

                        brand = new Brand
                        {
                            TenantId = tenantId,
                            Name = brandName,
                            Code = brCode,
                            IsActive = true
                        };
                        _context.Brands.Add(brand);
                        brands.Add(brand);
                        brandByName[brandName.ToLowerInvariant()] = brand;
                    }
                }

                // 3. Resolve or create Unit
                var unitRaw = ReadCell(row, unitIdx).Trim();
                Unit? unit = null;
                if (!string.IsNullOrWhiteSpace(unitRaw))
                {
                    var uLow = unitRaw.ToLowerInvariant();
                    unit = units.FirstOrDefault(u =>
                        u.Symbol.ToLowerInvariant() == uLow ||
                        u.Name.ToLowerInvariant() == uLow ||
                        u.Code.ToLowerInvariant() == uLow);
                }
                unit ??= units.FirstOrDefault(u => u.Symbol.Equals("pc", StringComparison.OrdinalIgnoreCase)) ?? units.FirstOrDefault();
                if (unit == null)
                {
                    var uLabel = string.IsNullOrWhiteSpace(unitRaw) ? "Piece" : unitRaw;
                    var uSym = string.IsNullOrWhiteSpace(unitRaw) ? "pc" : unitRaw;
                    unit = new Unit
                    {
                        TenantId = tenantId,
                        Name = uLabel,
                        Code = BuildShortCode(uSym, "UNIT"),
                        Symbol = uSym,
                        AllowDecimals = false,
                        DecimalPlaces = 2,
                        IsActive = true
                    };
                    _context.Units.Add(unit);
                    units.Add(unit);
                }

                // 4. Match TaxRate by GST %
                var matchedTax = taxRates.FirstOrDefault(t => Math.Abs(t.RatePercentage - parsedGstInput) < 0.01m)
                                 ?? taxRates.OrderBy(t => Math.Abs(t.RatePercentage - parsedGstInput)).FirstOrDefault();

                // 5. Resolve or create centralized Product
                var aliasVal = ReadCell(row, aliasIdx).Trim();
                var hsnVal = ReadCell(row, hsnIdx).Trim();
                if (!productByName.TryGetValue(productName.ToLowerInvariant(), out var product))
                {
                    var prodCode = $"PRD-{BuildShortCode(productName, "ITEM")}";
                    while (productCodes.Contains(prodCode))
                        prodCode = $"PRD-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";

                    product = new Product
                    {
                        TenantId = tenantId,
                        CategoryId = category.Id,
                        BrandId = brand?.Id,
                        Name = productName,
                        AliasName = string.IsNullOrWhiteSpace(aliasVal) ? null : aliasVal,
                        Code = prodCode,
                        HsnCode = string.IsNullOrWhiteSpace(hsnVal) ? null : hsnVal,
                        IsActive = true
                    };
                    _context.Products.Add(product);
                    products.Add(product);
                    productCodes.Add(prodCode);
                    productByName[productName.ToLowerInvariant()] = product;
                }
                else if (!string.IsNullOrWhiteSpace(aliasVal) && string.IsNullOrWhiteSpace(product.AliasName))
                {
                    product.AliasName = aliasVal;
                    product.UpdatedAt = DateTime.UtcNow;
                }

                // 6. Generate unique SKU if blank or already taken
                var finalSku = string.IsNullOrWhiteSpace(sku)
                    ? $"{product.Code}-V{variantBySku.Count + 1}"
                    : sku;
                while (variantBySku.ContainsKey(finalSku))
                    finalSku = $"{product.Code}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";

                // 7. Compute initial prices (respecting Inclusive/Exclusive GST mode)
                var rawNewSellInit = ReadCell(row, newSellingIdx);
                var rawCurrSellInit = ReadCell(row, sellingIdx);
                decimal initSell = 0m;
                if (TryParseDecimal(rawNewSellInit, out var pns) && pns > 0) initSell = pns;
                else if (TryParseDecimal(rawCurrSellInit, out var pcs) && pcs > 0) initSell = pcs;

                var effRate = matchedTax?.RatePercentage ?? parsedGstInput;
                var catalogSellInit = initSell > 0 && isExclusive
                    ? Math.Round(initSell * (1 + effRate / 100m), 2)
                    : Math.Round(initSell, 2);

                decimal initPurchase = TryParseDecimal(ReadCell(row, purchaseIdx), out var pp) && pp >= 0 ? Math.Round(pp, 2) : 0m;
                decimal initMrp = TryParseDecimal(ReadCell(row, mrpIdx), out var pm) && pm >= 0 ? Math.Round(pm, 2) : catalogSellInit;

                var finalVarName = string.IsNullOrWhiteSpace(variantName) ? "Standard" : variantName;
                variant = new ProductVariant
                {
                    TenantId = tenantId,
                    ProductId = product.Id,
                    Product = product,
                    VariantName = finalVarName,
                    SKU = finalSku,
                    UnitId = unit.Id,
                    TaxRateId = matchedTax?.Id,
                    TaxRate = matchedTax,
                    PurchasePrice = initPurchase,
                    SellingPrice = catalogSellInit,
                    MRP = initMrp,
                    ReorderLevel = 5m,
                    IsActive = true
                };
                _context.ProductVariants.Add(variant);
                await _context.SaveChangesAsync(cancellationToken);

                variantBySku[finalSku] = variant;
                variantByProdAndVarName[$"{productName.ToLowerInvariant()}||{finalVarName.ToLowerInvariant()}"] = variant;
                isNewVariant = true;
                pricesModified = true;
                result.CreatedProductsCount++;
            }

            var gstRate = variant.TaxRate?.RatePercentage ?? parsedGstInput;
            bool rowUpdatedPrice = false;

            if (!isNewVariant)
            {
                // Update Alias Name on existing product if provided in Excel and changed
                var aliasUpdate = ReadCell(row, aliasIdx).Trim();
                if (!string.IsNullOrWhiteSpace(aliasUpdate) && variant.Product != null &&
                    !string.Equals(aliasUpdate, variant.Product.AliasName, StringComparison.Ordinal))
                {
                    variant.Product.AliasName = aliasUpdate;
                    variant.Product.UpdatedAt = DateTime.UtcNow;
                    pricesModified = true;
                }

                // 1. Update Selling Price (prefer New Selling Price; fallback to Selling Price if changed)
                var rawNewSell = ReadCell(row, newSellingIdx);
                var rawCurrSell = ReadCell(row, sellingIdx);
                decimal? targetSellInput = null;
                bool sellIsExplicitNew = false;
                if (TryParseDecimal(rawNewSell, out var parsedNewSell) && parsedNewSell > 0)
                {
                    targetSellInput = parsedNewSell;
                    sellIsExplicitNew = true;
                }
                else if (!string.IsNullOrWhiteSpace(rawCurrSell) && TryParseDecimal(rawCurrSell, out var parsedCurrSell) && parsedCurrSell > 0)
                {
                    targetSellInput = parsedCurrSell;
                }

                if (targetSellInput.HasValue)
                {
                    var catalogSell = isExclusive
                        ? Math.Round(targetSellInput.Value * (1 + gstRate / 100m), 2)
                        : Math.Round(targetSellInput.Value, 2);

                    if ((sellIsExplicitNew || Math.Abs(catalogSell - variant.SellingPrice) >= 0.01m) &&
                        Math.Abs(catalogSell - variant.SellingPrice) >= 0.01m)
                    {
                        variant.SellingPrice = catalogSell;
                        variant.UpdatedAt = DateTime.UtcNow;
                        rowUpdatedPrice = true;
                        pricesModified = true;
                    }
                }

                // 2. Update Purchase Price / MRP if changed
                if (TryParseDecimal(ReadCell(row, purchaseIdx), out var parsedPurch) && parsedPurch >= 0 &&
                    Math.Abs(parsedPurch - variant.PurchasePrice) >= 0.01m)
                {
                    variant.PurchasePrice = Math.Round(parsedPurch, 2);
                    variant.UpdatedAt = DateTime.UtcNow;
                    rowUpdatedPrice = true;
                    pricesModified = true;
                }

                if (TryParseDecimal(ReadCell(row, mrpIdx), out var parsedMrp) && parsedMrp >= 0 &&
                    Math.Abs(parsedMrp - variant.MRP) >= 0.01m)
                {
                    variant.MRP = Math.Round(parsedMrp, 2);
                    variant.UpdatedAt = DateTime.UtcNow;
                    rowUpdatedPrice = true;
                    pricesModified = true;
                }

                if (rowUpdatedPrice) result.UpdatedPricesCount++;
            }

            // 3. Update Branch Quantity (prefer New Qty; fallback to Qty/Current Qty if changed)
            decimal? targetQty = null;
            if (TryParseDecimal(ReadCell(row, newQtyIdx), out var parsedNewQty) && parsedNewQty >= 0)
            {
                targetQty = parsedNewQty;
            }
            else if (TryParseDecimal(ReadCell(row, currentQtyIdx), out var parsedCurrQty) && parsedCurrQty >= 0)
            {
                targetQty = parsedCurrQty;
            }

            bool rowUpdatedQty = false;
            if (targetQty.HasValue)
            {
                AdityaPos.Core.Entities.Organization.Branch? targetBranch = null;
                var bKey = ReadCell(row, branchCodeIdx).Trim().ToUpperInvariant();
                if (!string.IsNullOrWhiteSpace(bKey))
                {
                    if (!branchByCode.TryGetValue(bKey, out targetBranch))
                        branchByName.TryGetValue(bKey, out targetBranch);
                }
                else if (defaultBranchId.HasValue && branchById.TryGetValue(defaultBranchId.Value, out var defBr))
                {
                    targetBranch = defBr;
                }
                else if (branches.Count == 1)
                {
                    targetBranch = branches[0];
                }

                if (targetBranch == null)
                {
                    result.ErrorCount++;
                    result.Errors.Add($"Row {rowNum} (SKU {sku}): Branch '{bKey}' not found. Select a default branch or include Branch Code.");
                    continue;
                }

                stockMap.TryGetValue((targetBranch.Id, variant.Id), out var currentQty);
                var delta = targetQty.Value - currentQty;

                if (Math.Abs(delta) >= 0.001m)
                {
                    if (!adjustmentsByBranch.TryGetValue(targetBranch.Id, out var adj))
                    {
                        adj = new StockAdjustment
                        {
                            TenantId = tenantId,
                            BranchId = targetBranch.Id,
                            AdjustmentNumber = $"BLK-{targetBranch.BranchCode}-{DateTime.UtcNow:yyyyMMddHHmmss}",
                            AdjustmentDate = DateTime.UtcNow,
                            Reason = StockAdjustmentReason.StockCountCorrection,
                            Notes = $"Bulk Excel Qty/Price update from {fileName}",
                            IsApproved = true,
                            ApprovedByUserId = userId,
                            ApprovedAt = DateTime.UtcNow
                        };
                        adjustmentsByBranch[targetBranch.Id] = adj;
                        _context.StockAdjustments.Add(adj);
                    }

                    var absDelta = Math.Abs(delta);
                    adj.Items.Add(new StockAdjustmentItem
                    {
                        TenantId = tenantId,
                        ProductVariantId = variant.Id,
                        AdjustmentType = delta > 0 ? StockAdjustmentType.Increase : StockAdjustmentType.Decrease,
                        Quantity = absDelta,
                        UnitCost = variant.PurchasePrice,
                        SellingPrice = variant.SellingPrice,
                        IsSellingPriceGstInclusive = !isExclusive
                    });

                    if (delta > 0)
                    {
                        await _inventoryService.StockInAsync(
                            targetBranch.Id,
                            variant.Id,
                            absDelta,
                            StockTransactionType.StockAdjustmentPlus,
                            adj.AdjustmentNumber,
                            userId,
                            $"Bulk Excel Qty Update ({currentQty} → {targetQty.Value})",
                            sourceDocType: "BulkExcelUpdate",
                            sourceDocId: adj.Id,
                            sourceDocNumber: adj.AdjustmentNumber,
                            cancellationToken: cancellationToken);
                    }
                    else
                    {
                        await _inventoryService.StockOutAsync(
                            targetBranch.Id,
                            variant.Id,
                            absDelta,
                            StockTransactionType.StockAdjustmentMinus,
                            adj.AdjustmentNumber,
                            userId,
                            $"Bulk Excel Qty Update ({currentQty} → {targetQty.Value})",
                            sourceDocType: "BulkExcelUpdate",
                            sourceDocId: adj.Id,
                            sourceDocNumber: adj.AdjustmentNumber,
                            cancellationToken: cancellationToken);
                    }

                    stockMap[(targetBranch.Id, variant.Id)] = targetQty.Value;
                    rowUpdatedQty = true;
                    result.UpdatedQtyCount++;
                }
            }

            if (!isNewVariant && !rowUpdatedPrice && !rowUpdatedQty)
            {
                result.SkippedRowsCount++;
            }
        }

        if (pricesModified || adjustmentsByBranch.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        result.SummaryMessage =
            $"Processed {result.TotalRows} rows: {result.CreatedProductsCount} new products created, {result.UpdatedQtyCount} quantities updated, {result.UpdatedPricesCount} prices updated, {result.SkippedRowsCount} unchanged/skipped" +
            (result.ErrorCount > 0 ? $", {result.ErrorCount} errors." : ".");

        return result;
    }

    private static string BuildShortCode(string name, string fallback)
    {
        var cleaned = new string((name ?? string.Empty).ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrWhiteSpace(cleaned)) return $"{fallback}{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";
        return cleaned.Length > 10 ? cleaned[..10] : cleaned;
    }

    private static string NormalizeHeader(string header)
    {
        if (string.IsNullOrWhiteSpace(header)) return string.Empty;
        return new string(header.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    }

    private static int? FindCol(Dictionary<string, int> colMap, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (colMap.TryGetValue(k, out var idx)) return idx;
        }
        return null;
    }

    private static string ReadCell(DataRow row, int? idx)
    {
        if (!idx.HasValue || idx.Value < 0 || idx.Value >= row.Table.Columns.Count) return string.Empty;
        var val = row[idx.Value];
        return val == null || val == DBNull.Value ? string.Empty : val.ToString() ?? string.Empty;
    }

    private static bool TryParseDecimal(string raw, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var cleaned = raw.Replace("₹", "").Replace(",", "").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}
