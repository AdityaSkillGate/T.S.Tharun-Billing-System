using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class DashboardAndReportingTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public DashboardAndReportingTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options, _tenantService);

        var tenant = new Tenant { Id = _tenantId, Name = "TS Tharun Paints", Code = "THARUN01" };
        var branch = new Branch { Id = _branchId, TenantId = _tenantId, Name = "Sankarankovil Main Branch", BranchCode = "BR-SKL-01", State = "Tamil Nadu", StateCode = "33" };
        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "PNT" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR", AllowDecimals = true };
        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 18%", RatePercentage = 18.00m, CgstRate = 9.00m, SgstRate = 9.00m, IgstRate = 18.00m };

        context.Tenants.Add(tenant);
        context.Branches.Add(branch);
        context.Categories.Add(category);
        context.Units.Add(unit);
        context.TaxRates.Add(taxRate18);

        context.SaveChanges();
        return context;
    }

    private (Product product, ProductVariant variant) SeedProductWithStock(AppDbContext context, decimal purchaseCost, decimal sellingPrice, decimal stockQty, string hsn = "3208")
    {
        var category = context.Categories.First();
        var unit = context.Units.First();
        var taxRate = context.TaxRates.First();

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Asian Paints Apex 20L",
            Code = $"PRD-{Guid.NewGuid():N}"[..10],
            HsnCode = hsn,
            CategoryId = category.Id,
            IsActive = true
        };
        context.Products.Add(product);

        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "White 20L",
            SKU = $"SKU-{Guid.NewGuid():N}"[..10],
            UnitId = unit.Id,
            TaxRateId = taxRate.Id,
            PurchasePrice = purchaseCost,
            SellingPrice = sellingPrice,
            MRP = sellingPrice * 1.1m,
            ReorderLevel = 5,
            IsActive = true
        };
        context.ProductVariants.Add(variant);

        var branchStock = new BranchStock
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            ProductVariantId = variant.Id,
            CurrentStock = stockQty,
            AllocatedStock = 0m,
            MinStockLevel = 5m,
            LastStockMovementAt = DateTime.UtcNow
        };
        context.BranchStocks.Add(branchStock);

        context.StockTransactions.Add(new StockTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            ProductVariantId = variant.Id,
            TransactionType = StockTransactionType.OpeningStock,
            QuantityIn = stockQty,
            QuantityOut = 0m,
            BalanceAfter = stockQty,
            TransactionDate = DateTime.UtcNow.AddDays(-2)
        });

        context.SaveChanges();
        return (product, variant);
    }

    [Fact]
    public async Task GetOwnerDashboardMetrics_ComputesSales_Profit_And_StockMovementCorrectly()
    {
        using var context = CreateDbContext();
        var reportingService = new ReportingService(context, _tenantService);

        var (_, variant) = SeedProductWithStock(context, purchaseCost: 1000m, sellingPrice: 1500m, stockQty: 20m);

        // Record a sale: 2 units @ 1500 = 3000 total (Cost = 2 * 1000 = 2000, Profit = 1000)
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            InvoiceNumber = "INV/2026-27/0001",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 3000m,
            TaxableAmount = 3000m,
            TotalTaxAmount = 0m,
            GrandTotal = 3000m,
            PaidAmount = 3000m,
            BalanceDue = 0m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Status = SaleStatus.Completed,
            Items = new List<SaleItem>
            {
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    ProductVariantId = variant.Id,
                    ProductName = "Asian Paints Apex 20L",
                    VariantName = "White 20L",
                    SKU = variant.SKU,
                    Quantity = 2m,
                    UnitPrice = 1500m,
                    UnitCost = 1000m,
                    TaxableAmount = 3000m,
                    LineTotal = 3000m
                }
            },
            Payments = new List<SalePayment>
            {
                new SalePayment
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    PaymentMethod = PaymentMethodType.Cash,
                    Amount = 3000m
                }
            }
        };
        context.Sales.Add(sale);

        // Record StockTransaction for sale (Stock Out)
        context.StockTransactions.Add(new StockTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            ProductVariantId = variant.Id,
            TransactionType = StockTransactionType.SaleGst,
            QuantityIn = 0m,
            QuantityOut = 2m,
            BalanceAfter = 18m,
            TransactionDate = DateTime.UtcNow
        });

        // Update branch stock
        var stock = await context.BranchStocks.FirstAsync(s => s.ProductVariantId == variant.Id);
        stock.CurrentStock = 18m;

        await context.SaveChangesAsync();

        // ACT
        var metrics = await reportingService.GetOwnerDashboardMetricsAsync(_branchId);

        // ASSERT
        Assert.NotNull(metrics);
        Assert.Equal(3000m, metrics.TodaySales);
        Assert.Equal(3000m, metrics.MonthSales);
        Assert.Equal(1, metrics.TodayInvoicesCount);
        Assert.Equal(1000m, metrics.MonthGrossProfit); // 3000 - 2000

        // Check stock movement bars
        Assert.NotNull(metrics.TopStockMovements);
        var movement = metrics.TopStockMovements.FirstOrDefault(m => m.ProductVariantId == variant.Id);
        Assert.NotNull(movement);
        Assert.Equal(20m, movement.StockInQuantity);
        Assert.Equal(2m, movement.StockOutQuantity);
        Assert.Equal(18m, movement.CurrentStockQuantity);
    }

    [Fact]
    public async Task GetSalesReport_FiltersAndCalculatesTotalsCorrectly()
    {
        using var context = CreateDbContext();
        var reportingService = new ReportingService(context, _tenantService);

        var (_, variant) = SeedProductWithStock(context, 500m, 800m, 10m);

        var sale1 = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            InvoiceNumber = "INV/2026-27/0002",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 800m,
            TaxableAmount = 800m,
            GrandTotal = 800m,
            PaidAmount = 800m,
            PrimaryPaymentMethod = PaymentMethodType.UPI,
            Status = SaleStatus.Completed,
            Items = new List<SaleItem>
            {
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    ProductVariantId = variant.Id,
                    Quantity = 1m,
                    UnitPrice = 800m,
                    TaxableAmount = 800m,
                    LineTotal = 800m
                }
            },
            Payments = new List<SalePayment>
            {
                new SalePayment { Id = Guid.NewGuid(), TenantId = _tenantId, PaymentMethod = PaymentMethodType.UPI, Amount = 800m }
            }
        };
        context.Sales.Add(sale1);
        await context.SaveChangesAsync();

        var filter = new SalesReportFilterRequest
        {
            BranchId = _branchId,
            FromDate = DateTime.UtcNow.AddDays(-1),
            ToDate = DateTime.UtcNow.AddDays(1)
        };

        var report = await reportingService.GetSalesReportAsync(filter);

        Assert.NotEmpty(report);
        Assert.Contains(report, r => r.InvoiceNumber == "INV/2026-27/0002" && r.PaymentMethod == "UPI");
    }

    [Fact]
    public async Task GetGstSummaryReport_AggregatesHsnAndTaxLiabilityCorrectly()
    {
        using var context = CreateDbContext();
        var reportingService = new ReportingService(context, _tenantService);

        var (_, variant) = SeedProductWithStock(context, 1000m, 1180m, 15m, hsn: "3208");

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            InvoiceNumber = "INV/2026-27/0003",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 1000m,
            TaxableAmount = 1000m,
            CgstAmount = 90m,
            SgstAmount = 90m,
            TotalTaxAmount = 180m,
            GrandTotal = 1180m,
            PaidAmount = 1180m,
            Status = SaleStatus.Completed,
            Items = new List<SaleItem>
            {
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    ProductVariantId = variant.Id,
                    HsnCode = "3208",
                    Quantity = 1m,
                    UnitPrice = 1180m,
                    TaxableAmount = 1000m,
                    CgstAmount = 90m,
                    SgstAmount = 90m,
                    IgstAmount = 0m,
                    TotalTaxAmount = 180m,
                    LineTotal = 1180m
                }
            }
        };
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var gstSummary = await reportingService.GetGstSummaryReportAsync(_branchId, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));

        Assert.NotNull(gstSummary);
        Assert.Equal(1000m, gstSummary.TotalTaxableAmount);
        Assert.Equal(90m, gstSummary.TotalCgstAmount);
        Assert.Equal(90m, gstSummary.TotalSgstAmount);
        Assert.Equal(180m, gstSummary.TotalTaxCollected);

        var hsnRow = gstSummary.HsnSummaries.FirstOrDefault(h => h.HsnCode == "3208");
        Assert.NotNull(hsnRow);
        Assert.Equal(1000m, hsnRow.TaxableAmount);
        Assert.Equal(180m, hsnRow.TotalTax);
    }

    [Fact]
    public async Task GetOutstandingReport_ReturnsReceivablesAndPayables()
    {
        using var context = CreateDbContext();
        var reportingService = new ReportingService(context, _tenantService);

        // Seed Customer with Credit Sale
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Muthu Contractor",
            Phone = "9876543210",
            OutstandingBalance = 4500m,
            IsActive = true
        };
        context.Customers.Add(customer);

        // Seed Supplier with Pending Payable
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Asian Paints Depot Madurai",
            Code = "SUP-AP-01",
            Phone = "04522334455",
            OutstandingBalance = 25000m,
            IsActive = true
        };
        context.Suppliers.Add(supplier);

        await context.SaveChangesAsync();

        var outstanding = await reportingService.GetOutstandingReportAsync();

        Assert.NotNull(outstanding);
        Assert.Equal(4500m, outstanding.TotalReceivableFromCustomers);
        Assert.Equal(25000m, outstanding.TotalPayableToSuppliers);
        Assert.Contains(outstanding.CustomersDue, c => c.Name == "Muthu Contractor" && c.BalanceDue == 4500m);
        Assert.Contains(outstanding.SuppliersDue, s => s.Name == "Asian Paints Depot Madurai" && s.BalanceDue == 25000m);
    }

    [Fact]
    public async Task ExportSalesReportCsv_ProducesValidUtf8CsvData()
    {
        using var context = CreateDbContext();
        var reportingService = new ReportingService(context, _tenantService);

        var (_, variant) = SeedProductWithStock(context, 100m, 150m, 5m);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchId,
            InvoiceNumber = "INV/2026-27/0004",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 150m,
            TaxableAmount = 150m,
            GrandTotal = 150m,
            PaidAmount = 150m,
            Status = SaleStatus.Completed,
            Items = new List<SaleItem>
            {
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    ProductVariantId = variant.Id,
                    Quantity = 1m,
                    UnitPrice = 150m,
                    TaxableAmount = 150m,
                    LineTotal = 150m
                }
            }
        };
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var csvBytes = await reportingService.ExportSalesReportCsvAsync(new SalesReportFilterRequest { BranchId = _branchId });

        Assert.NotNull(csvBytes);
        Assert.True(csvBytes.Length > 0);

        var csvString = Encoding.UTF8.GetString(csvBytes);
        Assert.Contains("Invoice Number,Date,Branch,Customer,Document Type", csvString);
        Assert.Contains("INV/2026-27/0004", csvString);
    }
}
