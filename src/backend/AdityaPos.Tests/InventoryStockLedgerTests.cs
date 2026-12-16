using AdityaPos.Api.Controllers;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class InventoryStockLedgerTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    // Two Companies
    private readonly Guid _companyTharunId = Guid.NewGuid();
    private readonly Guid _companyUnitechId = Guid.NewGuid();

    // Five Physical Branches
    private readonly Guid _branchTstpSklId = Guid.NewGuid(); // T.S. Tharun Paints - Sankarankovil
    private readonly Guid _branchTstpVlgId = Guid.NewGuid(); // T.S. Tharun Paints - Vennilingapuram
    private readonly Guid _branchUtMduId = Guid.NewGuid();   // UniTech - Madurai Head Office
    private readonly Guid _branchUtTnvId = Guid.NewGuid();   // UniTech - Tirunelveli
    private readonly Guid _branchUtSklId = Guid.NewGuid();   // UniTech - Sankarankovil

    private readonly Guid _userId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public InventoryStockLedgerTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private AppDbContext CreateDbContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options, _tenantService);

        // 1. Tenant
        var tenant = new Tenant { Id = _tenantId, Name = "T.S. Tharun Paints & UniTech", Code = "TSTP-UT" };
        context.Tenants.Add(tenant);

        // 2. Two Companies
        var compTharun = new Company
        {
            Id = _companyTharunId,
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            StateCode = "33",
            State = "Tamil Nadu",
            City = "Sankarankovil"
        };
        var compUnitech = new Company
        {
            Id = _companyUnitechId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech Construction Chemicals",
            GSTIN = "33EXLPS0720R2ZV",
            StateCode = "33",
            State = "Tamil Nadu",
            City = "Madurai"
        };
        context.Companies.AddRange(compTharun, compUnitech);

        // 3. Five Physical Branches
        var b1 = new Branch { Id = _branchTstpSklId, TenantId = _tenantId, CompanyId = _companyTharunId, Name = "T.S. Tharun Paints – Sankarankovil", BranchCode = "TSTP-SKL", State = "Tamil Nadu", StateCode = "33" };
        var b2 = new Branch { Id = _branchTstpVlgId, TenantId = _tenantId, CompanyId = _companyTharunId, Name = "T.S. Tharun Paints – Vennilingapuram", BranchCode = "TSTP-VLG", State = "Tamil Nadu", StateCode = "33" };
        var b3 = new Branch { Id = _branchUtMduId, TenantId = _tenantId, CompanyId = _companyUnitechId, Name = "UniTech – Madurai Head Office", BranchCode = "UT-MDU", State = "Tamil Nadu", StateCode = "33" };
        var b4 = new Branch { Id = _branchUtTnvId, TenantId = _tenantId, CompanyId = _companyUnitechId, Name = "UniTech – Tirunelveli", BranchCode = "UT-TNV", State = "Tamil Nadu", StateCode = "33" };
        var b5 = new Branch { Id = _branchUtSklId, TenantId = _tenantId, CompanyId = _companyUnitechId, Name = "UniTech – Sankarankovil", BranchCode = "UT-SKL", State = "Tamil Nadu", StateCode = "33" };
        context.Branches.AddRange(b1, b2, b3, b4, b5);

        // 4. Categories, Brands, Units, TaxRates
        var catPaint = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "PNT" };
        var catChem = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Construction Chemicals", Code = "CHEM" };
        var brandAp = new Brand { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Asian Paints", Code = "AP" };
        var brandFos = new Brand { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Fosroc", Code = "FOS" };
        var unitLtr = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR", AllowDecimals = true };
        var unitKg = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Kg", Code = "KG", AllowDecimals = true };
        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 18%", RatePercentage = 18m, CgstRate = 9m, SgstRate = 9m, IgstRate = 18m };

        context.Categories.AddRange(catPaint, catChem);
        context.Brands.AddRange(brandAp, brandFos);
        context.Units.AddRange(unitLtr, unitKg);
        context.TaxRates.Add(taxRate18);

        // 5. User
        var user = new User
        {
            Id = _userId,
            TenantId = _tenantId,
            Username = "sermaraj_proprietor",
            Email = "sermaraj@unitech.com",
            FullName = "T. S. Sermaraj"
        };
        context.Users.Add(user);

        // User branch access: user has access to TSTP-SKL and UT-MDU
        context.UserBranchAccesses.Add(new UserBranchAccess { Id = Guid.NewGuid(), UserId = _userId, BranchId = _branchTstpSklId, IsDefault = true });
        context.UserBranchAccesses.Add(new UserBranchAccess { Id = Guid.NewGuid(), UserId = _userId, BranchId = _branchUtMduId });

        // 6. Tenant Settings (Disallow negative stock by default)
        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = false
        });
        context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = _tenantId,
            IsGstRegistered = true,
            GSTIN = "33EXLPS0720R1ZW",
            IsTaxInclusivePricing = true,
            StateCode = "33",
            StateName = "Tamil Nadu"
        });

        context.SaveChanges();
        return context;
    }

    private async Task<(Product product, ProductVariant variant)> CreateSampleVariantAsync(
        AppDbContext context,
        string name,
        string sku,
        decimal sellingPrice,
        decimal purchasePrice)
    {
        var category = await context.Categories.FirstAsync();
        var brand = await context.Brands.FirstAsync();
        var unit = await context.Units.FirstAsync();
        var taxRate = await context.TaxRates.FirstAsync();

        var product = new Product
        {
            TenantId = _tenantId,
            CategoryId = category.Id,
            BrandId = brand.Id,
            Name = name,
            Code = $"PRD-{Guid.NewGuid():N}"[..8].ToUpper(),
            HsnCode = "3209"
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "Standard Unit",
            SKU = sku,
            PrimaryBarcode = $"890{Guid.NewGuid():N}"[..13],
            UnitId = unit.Id,
            TaxRateId = taxRate.Id,
            PurchasePrice = purchasePrice,
            SellingPrice = sellingPrice,
            MRP = sellingPrice * 1.1m,
            ReorderLevel = 10m
        };
        context.ProductVariants.Add(variant);
        await context.SaveChangesAsync();

        return (product, variant);
    }

    [Fact]
    public async Task BranchStock_IsStrictlyIsolated_BetweenBranchesAndCompanies()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Apex Ultima Paint", "SKU-APEX-01", 600m, 400m);

        // Inward 100 units to T.S. Tharun Paints Sankarankovil
        await inventoryService.StockInAsync(
            _branchTstpSklId,
            variant.Id,
            100m,
            StockTransactionType.OpeningStock,
            "INIT-01",
            _userId,
            "Initial Seed Stock");

        // Inward 30 units to UniTech Madurai
        await inventoryService.StockInAsync(
            _branchUtMduId,
            variant.Id,
            30m,
            StockTransactionType.OpeningStock,
            "INIT-02",
            _userId,
            "Initial Seed Stock");

        var stockSkl = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        var stockMdu = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchUtMduId && s.ProductVariantId == variant.Id);
        var stockVlg = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpVlgId && s.ProductVariantId == variant.Id);

        Assert.NotNull(stockSkl);
        Assert.Equal(100m, stockSkl.CurrentStock);
        Assert.Equal(_companyTharunId, stockSkl.CompanyId);

        Assert.NotNull(stockMdu);
        Assert.Equal(30m, stockMdu.CurrentStock);
        Assert.Equal(_companyUnitechId, stockMdu.CompanyId);

        // Branch 2 (Vennilingapuram) should have no stock record yet
        Assert.Null(stockVlg);
    }

    [Fact]
    public async Task SaleCheckout_DeductsBranchStock_AndCreatesTraceableStockTransaction()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Royale Luxury Emulsion", "SKU-ROY-01", 500m, 350m);

        // Seed stock: 50 units
        await inventoryService.StockInAsync(
            _branchTstpSklId,
            variant.Id,
            50m,
            StockTransactionType.OpeningStock,
            "INIT-ROY",
            _userId,
            "Opening Stock");

        // Perform sale checkout of 5 units
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchTstpSklId,
            CustomerName = "Retail Customer",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 2500m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 5m,
                    UnitPrice = 500m
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _userId);
        Assert.NotNull(sale);

        // Verify branch stock is reduced to 45
        var stock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        Assert.NotNull(stock);
        Assert.Equal(45m, stock.CurrentStock);
        Assert.Equal(45m, stock.AvailableStock);

        // Verify stock ledger transaction
        var ledgerTx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.BranchId == _branchTstpSklId && t.SourceDocumentType == "Sale" && t.SourceDocumentId == sale.Id);

        Assert.NotNull(ledgerTx);
        Assert.Equal(50m, ledgerTx.QuantityBefore);
        Assert.Equal(5m, ledgerTx.QuantityOut);
        Assert.Equal(45m, ledgerTx.QuantityAfter);
        Assert.Equal(sale.InvoiceNumber, ledgerTx.SourceDocumentNumber);
        Assert.Equal(_companyTharunId, ledgerTx.CompanyId);
        Assert.Equal(variant.ProductId, ledgerTx.ProductId);
    }

    [Fact]
    public async Task SaleCheckout_BlocksNegativeStock_WhenPolicyDisallows()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Premium Primer", "SKU-PRIM-01", 200m, 120m);

        // Stock available: only 3 units
        await inventoryService.StockInAsync(
            _branchTstpSklId,
            variant.Id,
            3m,
            StockTransactionType.OpeningStock,
            "INIT-PRIM",
            _userId,
            "Opening Stock");

        // Attempt to checkout 10 units
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchTstpSklId,
            CustomerName = "Overdraft Customer",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 2000m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 10m,
                    UnitPrice = 200m
                }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => saleService.CheckoutSaleAsync(request, _userId));
        Assert.Contains("Insufficient stock", ex.Message);
        Assert.Contains("Available: 3", ex.Message);

        // Verify stock is untouched
        var stock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        Assert.NotNull(stock);
        Assert.Equal(3m, stock.CurrentStock);
    }

    [Fact]
    public async Task PurchaseReceipt_InwardsStock_AndCreatesTraceableStockTransaction()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var purchaseService = new PurchaseService(context, _tenantService, inventoryService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Tile Adhesive TA-101", "SKU-TA-101", 450m, 300m);

        // Create a supplier
        var supplier = new Supplier
        {
            TenantId = _tenantId,
            Code = "SUP-FOS",
            Name = "Fosroc Chemicals India Ltd",
            Phone = "9840012345",
            GSTIN = "33AAACF1234F1Z8"
        };
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();

        // Create and inward purchase receipt
        var receiptRequest = new CreatePurchaseReceiptRequest
        {
            BranchId = _branchUtMduId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "VINV-998811",
            Items = new List<PurchaseReceiptItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    ReceivedQuantity = 40m,
                    UnitCost = 300m
                }
            }
        };

        var receipt = await purchaseService.CreatePurchaseReceiptAsync(receiptRequest, _userId);
        Assert.NotNull(receipt);

        // Verify branch stock has 40 units
        var stock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchUtMduId && s.ProductVariantId == variant.Id);
        Assert.NotNull(stock);
        Assert.Equal(40m, stock.CurrentStock);
        Assert.Equal(_companyUnitechId, stock.CompanyId);

        // Verify stock transaction
        var ledgerTx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.BranchId == _branchUtMduId && t.SourceDocumentType == "PurchaseReceipt" && t.SourceDocumentId == receipt.Id);

        Assert.NotNull(ledgerTx);
        Assert.Equal(0m, ledgerTx.QuantityBefore);
        Assert.Equal(40m, ledgerTx.QuantityIn);
        Assert.Equal(40m, ledgerTx.QuantityAfter);
        Assert.Equal(receipt.ReceiptNumber, ledgerTx.SourceDocumentNumber);
    }

    [Fact]
    public async Task SaleVoid_RestoresBranchStock_AndRecordsCancellationLedger()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Enamel Gloss White", "SKU-ENM-01", 300m, 180m);

        // 20 initial stock
        await inventoryService.StockInAsync(_branchTstpSklId, variant.Id, 20m, StockTransactionType.OpeningStock, "INIT-ENM", _userId, "Opening");

        // Checkout 8 units
        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchTstpSklId,
            CustomerName = "Walk-in",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 2400m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 8m, UnitPrice = 300m }
            }
        }, _userId);

        var stockAfterSale = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        Assert.Equal(12m, stockAfterSale!.CurrentStock);

        // Cancel the sale
        var cancelled = await saleService.CancelSaleAsync(sale.Id, "Customer cancelled before packing", _userId);
        Assert.NotNull(cancelled);

        // Verify stock restored back to 20
        var stockAfterVoid = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        Assert.Equal(20m, stockAfterVoid!.CurrentStock);

        // Verify cancellation ledger transaction
        var voidTx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.BranchId == _branchTstpSklId && t.SourceDocumentType == "SaleCancellation" && t.SourceDocumentId == sale.Id);

        Assert.NotNull(voidTx);
        Assert.Equal(12m, voidTx.QuantityBefore);
        Assert.Equal(8m, voidTx.QuantityIn);
        Assert.Equal(20m, voidTx.QuantityAfter);
        Assert.Equal(sale.InvoiceNumber, voidTx.SourceDocumentNumber);
    }

    [Fact]
    public async Task StockAdjustment_RecordsCorrectQuantities_AndMandatoryReason()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Thinner 1L", "SKU-THN-01", 150m, 90m);

        // Seed 15 units
        await inventoryService.StockInAsync(_branchTstpVlgId, variant.Id, 15m, StockTransactionType.OpeningStock, "INIT-THN", _userId, "Opening");

        // Create adjustment: Damaged -2 units
        var adjRequest = new CreateStockAdjustmentRequest
        {
            BranchId = _branchTstpVlgId,
            Reason = StockAdjustmentReason.Damaged,
            Notes = "Broken during container transit",
            Items = new List<StockAdjustmentItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    AdjustmentType = StockAdjustmentType.Decrease,
                    Quantity = 2m,
                    UnitCost = 90m,
                    Notes = "2 tins leaking"
                }
            }
        };

        var adj = await inventoryService.CreateStockAdjustmentAsync(adjRequest, _userId);
        Assert.NotNull(adj);

        // Verify branch stock is now 13
        var stock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchTstpVlgId && s.ProductVariantId == variant.Id);
        Assert.Equal(13m, stock!.CurrentStock);

        // Verify ledger entry
        var adjTx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.BranchId == _branchTstpVlgId && t.SourceDocumentType == "StockAdjustment" && t.SourceDocumentId == adj.Id);

        Assert.NotNull(adjTx);
        Assert.Equal(15m, adjTx.QuantityBefore);
        Assert.Equal(2m, adjTx.QuantityOut);
        Assert.Equal(13m, adjTx.QuantityAfter);
        Assert.Equal(adj.AdjustmentNumber, adjTx.SourceDocumentNumber);
    }

    [Fact]
    public async Task StockOut_IdempotencyGuard_PreventsDuplicateDeduction()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Anti Termite Chemical", "SKU-TERM-01", 850m, 600m);

        // Seed 20 units
        await inventoryService.StockInAsync(_branchUtTnvId, variant.Id, 20m, StockTransactionType.OpeningStock, "INIT-TERM", _userId, "Opening");

        var docId = Guid.NewGuid();
        var docNumber = "INV-2026-TEST-01";

        // First deduction of 5 units
        var stock1 = await inventoryService.StockOutAsync(
            _branchUtTnvId,
            variant.Id,
            5m,
            StockTransactionType.SaleGst,
            docNumber,
            _userId,
            "Sale",
            sourceDocType: "Sale",
            sourceDocId: docId,
            sourceDocNumber: docNumber);

        Assert.Equal(15m, stock1.CurrentStock);

        // Second deduction call with IDENTICAL source doc (retry/network replay)
        var stock2 = await inventoryService.StockOutAsync(
            _branchUtTnvId,
            variant.Id,
            5m,
            StockTransactionType.SaleGst,
            docNumber,
            _userId,
            "Sale",
            sourceDocType: "Sale",
            sourceDocId: docId,
            sourceDocNumber: docNumber);

        // Idempotency guard prevents double-deduction: stock remains 15!
        Assert.Equal(15m, stock2.CurrentStock);

        var txCount = await context.StockTransactions.CountAsync(t => t.SourceDocumentId == docId);
        Assert.Equal(1, txCount);
    }

    [Fact]
    public async Task GetConsolidatedStock_AggregatesAcross5Branches_Accurately()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var (_, variant) = await CreateSampleVariantAsync(context, "Waterproofing Chemical WP-500", "SKU-WP-500", 1200m, 800m);

        // Distribute stock across all 5 branches
        await inventoryService.StockInAsync(_branchTstpSklId, variant.Id, 20m, StockTransactionType.OpeningStock, "OP-1", _userId, "Op");
        await inventoryService.StockInAsync(_branchTstpVlgId, variant.Id, 15m, StockTransactionType.OpeningStock, "OP-2", _userId, "Op");
        await inventoryService.StockInAsync(_branchUtMduId, variant.Id, 50m, StockTransactionType.OpeningStock, "OP-3", _userId, "Op");
        await inventoryService.StockInAsync(_branchUtTnvId, variant.Id, 25m, StockTransactionType.OpeningStock, "OP-4", _userId, "Op");
        await inventoryService.StockInAsync(_branchUtSklId, variant.Id, 10m, StockTransactionType.OpeningStock, "OP-5", _userId, "Op");

        // 1. Query consolidated across all branches
        var consolidated = await inventoryService.GetConsolidatedStockAsync();
        Assert.Single(consolidated);

        var item = consolidated.First();
        Assert.Equal(120m, item.TotalAvailableStock); // 20 + 15 + 50 + 25 + 10 = 120
        Assert.Equal(120m, item.TotalCurrentStock);
        Assert.Equal(120m * 800m, item.TotalStockValue); // 96,000 INR
        Assert.Equal(5, item.BranchStocks.Count);

        // 2. Query filtered by UniTech company
        var unitechConsolidated = await inventoryService.GetConsolidatedStockAsync(companyId: _companyUnitechId);
        Assert.Single(unitechConsolidated);
        var utItem = unitechConsolidated.First();
        Assert.Equal(85m, utItem.TotalAvailableStock); // 50 + 25 + 10 = 85
        Assert.Equal(3, utItem.BranchStocks.Count);
    }

    [Fact]
    public async Task GetInventorySummary_CalculatesOverallAndCompanyKPIs()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);

        var (_, varPaints) = await CreateSampleVariantAsync(context, "Interior Emulsion", "SKU-INT-01", 500m, 300m);
        var (_, varChem) = await CreateSampleVariantAsync(context, "Tile Grout Epoxy", "SKU-GRT-01", 700m, 450m);

        // Seed stock for Tharun Paints
        await inventoryService.StockInAsync(_branchTstpSklId, varPaints.Id, 40m, StockTransactionType.OpeningStock, "S1", _userId, "Seed");

        // Seed stock for UniTech
        await inventoryService.StockInAsync(_branchUtMduId, varChem.Id, 60m, StockTransactionType.OpeningStock, "S2", _userId, "Seed");

        var summary = await inventoryService.GetInventorySummaryAsync();
        Assert.NotNull(summary);

        Assert.Equal(2, summary.TotalDistinctVariants);
        Assert.Equal(100m, summary.TotalStockQuantity); // 40 + 60
        Assert.Equal((40m * 300m) + (60m * 450m), summary.TotalStockValue); // 12000 + 27000 = 39000
        Assert.Equal(2, summary.CompanySummaries.Count);

        var tharunSummary = summary.CompanySummaries.FirstOrDefault(c => c.CompanyId == _companyTharunId);
        Assert.NotNull(tharunSummary);
        Assert.Equal(40m, tharunSummary.TotalStockQuantity);

        var unitechSummary = summary.CompanySummaries.FirstOrDefault(c => c.CompanyId == _companyUnitechId);
        Assert.NotNull(unitechSummary);
        Assert.Equal(60m, unitechSummary.TotalStockQuantity);
    }

    [Fact]
    public async Task InventoryController_BlocksUnauthorizedBranchAccess()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);

        // Setup mock user service for a user with access ONLY to TSTP-SKL
        var mockUser = new MockCurrentUserService
        {
            UserId = _userId,
            TenantId = _tenantId,
            BranchId = _branchTstpSklId,
            IsSuperAdmin = false,
            Roles = new List<string> { "Branch Cashier" }
        };

        var controller = new InventoryController(inventoryService, mockUser, context);

        // 1. Authorized branch: TSTP-SKL -> 200 OK
        var okResult = await controller.GetStockLevels(_branchTstpSklId);
        Assert.IsType<OkObjectResult>(okResult);

        // 2. Unauthorized branch: UT-TNV (User has access to TSTP-SKL and UT-MDU only, not UT-TNV) -> 403 Forbid
        var forbidResult = await controller.GetStockLevels(_branchUtTnvId);
        Assert.IsType<ForbidResult>(forbidResult);
    }

    [Fact]
    public async Task CreateStockAdjustment_WithIncludeAndNonIncludeGstSellingPrice_NormalizesVariantSellingPrice()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);

        var (_, variant) = await CreateSampleVariantAsync(context, "Supplier List Primer", "SKU-PRM-01", 100m, 80m);

        // 1. Non-Include GST (18% GST auto-applied): 100 -> 118.00 effective catalog selling price
        var adjExcl = await inventoryService.CreateStockAdjustmentAsync(new CreateStockAdjustmentRequest
        {
            BranchId = _branchTstpSklId,
            Reason = StockAdjustmentReason.StockCountCorrection,
            Notes = "Supplier Excl-GST price update",
            Items = new List<StockAdjustmentItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    AdjustmentType = StockAdjustmentType.Increase,
                    Quantity = 10m,
                    UnitCost = 85m,
                    SellingPrice = 100m,
                    IsSellingPriceGstInclusive = false,
                    Notes = "Non-Include GST list price"
                }
            }
        }, _userId);

        Assert.Single(adjExcl.Items);
        Assert.Equal(100m, adjExcl.Items[0].SellingPrice);
        Assert.False(adjExcl.Items[0].IsSellingPriceGstInclusive);
        Assert.Equal(118m, adjExcl.Items[0].EffectiveSellingPrice);

        var updatedAfterExcl = await context.ProductVariants.FirstAsync(v => v.Id == variant.Id);
        Assert.Equal(118m, updatedAfterExcl.SellingPrice);
        Assert.Equal(85m, updatedAfterExcl.PurchasePrice);

        // 2. Include GST: 236 stays 236.00
        var adjIncl = await inventoryService.CreateStockAdjustmentAsync(new CreateStockAdjustmentRequest
        {
            BranchId = _branchTstpSklId,
            Reason = StockAdjustmentReason.StockCountCorrection,
            Notes = "Supplier Incl-GST price update",
            Items = new List<StockAdjustmentItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    AdjustmentType = StockAdjustmentType.Increase,
                    Quantity = 5m,
                    UnitCost = 180m,
                    SellingPrice = 236m,
                    IsSellingPriceGstInclusive = true,
                    Notes = "Include GST list price"
                }
            }
        }, _userId);

        Assert.Single(adjIncl.Items);
        Assert.Equal(236m, adjIncl.Items[0].SellingPrice);
        Assert.True(adjIncl.Items[0].IsSellingPriceGstInclusive);
        Assert.Equal(236m, adjIncl.Items[0].EffectiveSellingPrice);

        var updatedAfterIncl = await context.ProductVariants.FirstAsync(v => v.Id == variant.Id);
        Assert.Equal(236m, updatedAfterIncl.SellingPrice);
        Assert.Equal(180m, updatedAfterIncl.PurchasePrice);
    }

    [Fact]
    public async Task CreateStockAdjustment_WithNewStockReasonAndIncrease_AddsStockAndRecordsReason()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var (_, variant) = await CreateSampleVariantAsync(context, "New Arrival Emulsion", "SKU-NEW-01", 400m, 300m);

        var adjustment = await inventoryService.CreateStockAdjustmentAsync(new CreateStockAdjustmentRequest
        {
            BranchId = _branchTstpSklId,
            Reason = StockAdjustmentReason.NewStock,
            Notes = "Opening batch arrived at counter",
            Items = new List<StockAdjustmentItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    AdjustmentType = StockAdjustmentType.Increase,
                    Quantity = 12m,
                    UnitCost = 300m,
                    SellingPrice = 400m,
                    IsSellingPriceGstInclusive = true
                }
            }
        }, _userId);

        Assert.Equal(StockAdjustmentReason.NewStock, adjustment.Reason);
        Assert.Equal(12m, adjustment.Items.First().Quantity);

        var stock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchTstpSklId && s.ProductVariantId == variant.Id);
        Assert.Equal(12m, stock.CurrentStock);
    }
}
