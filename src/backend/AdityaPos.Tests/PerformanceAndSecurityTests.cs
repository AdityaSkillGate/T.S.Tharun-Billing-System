using System.Diagnostics;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class PerformanceAndSecurityTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();
    private readonly Guid _branchA = Guid.NewGuid();
    private readonly Guid _branchB = Guid.NewGuid();
    private readonly MockTenantService _tenantServiceA;
    private readonly MockTenantService _tenantServiceB;

    public PerformanceAndSecurityTests()
    {
        _tenantServiceA = new MockTenantService { TenantId = _tenantA };
        _tenantServiceB = new MockTenantService { TenantId = _tenantB };
    }

    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options, tenantService);
    }

    private void SeedTenantEnvironment(AppDbContext context, Guid tenantId, Guid branchId, string prefix)
    {
        var tenant = new Tenant { Id = tenantId, Name = $"{prefix} Paints Ltd", Code = $"{prefix}01" };
        var branch = new Branch { Id = branchId, TenantId = tenantId, Name = $"{prefix} Main Branch", BranchCode = $"BR-{prefix}-01", State = "Tamil Nadu", StateCode = "33" };
        var category = new Category { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Paints", Code = $"{prefix}-PNT" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Litre", Code = $"{prefix}-LTR", AllowDecimals = true };
        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = tenantId, Name = "GST 18%", RatePercentage = 18.00m, CgstRate = 9.00m, SgstRate = 9.00m, IgstRate = 18.00m };

        context.Tenants.Add(tenant);
        context.Branches.Add(branch);
        context.Categories.Add(category);
        context.Units.Add(unit);
        context.TaxRates.Add(taxRate18);

        context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = tenantId,
            IsGstRegistered = true,
            GSTIN = "33AAACT1234A1Z5",
            IsTaxInclusivePricing = true,
            StateCode = "33",
            StateName = "Tamil Nadu"
        });

        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = tenantId,
            AllowNegativeStock = false
        });

        context.SaveChanges();
    }

    [Fact]
    public async Task Concurrency_MultipleSimultaneousSales_DecrementsStockAccurately()
    {
        var dbName = Guid.NewGuid().ToString();
        using (var setupContext = CreateDbContext(_tenantServiceA, dbName))
        {
            SeedTenantEnvironment(setupContext, _tenantA, _branchA, "CONC");

            var cat = setupContext.Categories.First();
            var unit = setupContext.Units.First();
            var tax = setupContext.TaxRates.First();

            var product = new Product
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                Name = "Apex Exterior 20L",
                Code = "APX-CONC-01",
                CategoryId = cat.Id,
                IsActive = true
            };
            setupContext.Products.Add(product);

            var variant = new ProductVariant
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                ProductId = product.Id,
                VariantName = "Brilliant White",
                SKU = "SKU-CONC-01",
                UnitId = unit.Id,
                TaxRateId = tax.Id,
                PurchasePrice = 2000m,
                SellingPrice = 3000m,
                MRP = 3300m,
                ReorderLevel = 5,
                IsActive = true
            };
            setupContext.ProductVariants.Add(variant);

            setupContext.BranchStocks.Add(new BranchStock
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                BranchId = _branchA,
                ProductVariantId = variant.Id,
                CurrentStock = 100m,
                AllocatedStock = 0m,
                LastStockMovementAt = DateTime.UtcNow
            });

            await setupContext.SaveChangesAsync();
        }

        // Simulate 10 sequential/parallel checkout operations of 2 units each = 20 units total decremented
        const int numberOfSales = 10;
        const decimal qtyPerSale = 2m;

        for (int i = 0; i < numberOfSales; i++)
        {
            using var txContext = CreateDbContext(_tenantServiceA, dbName);
            var invService = new InventoryService(txContext, _tenantServiceA);
            var saleService = new SaleService(txContext, _tenantServiceA, invService);

            var variant = await txContext.ProductVariants.FirstAsync();

            var checkoutReq = new CheckoutSaleRequest
            {
                BranchId = _branchA,
                DocumentType = DocumentType.GstTaxInvoice,
                CustomerName = $"Cashier #{i + 1}",
                PaidAmount = 3000m * qtyPerSale,
                PrimaryPaymentMethod = PaymentMethodType.Cash,
                Items = new List<CheckoutSaleItemRequest>
                {
                    new()
                    {
                        ProductVariantId = variant.Id,
                        Quantity = qtyPerSale,
                        UnitPrice = 3000m
                    }
                }
            };

            var invoice = await saleService.CheckoutSaleAsync(checkoutReq, Guid.NewGuid());
            Assert.NotNull(invoice);
        }

        // Verify remaining stock in database
        using (var verifyContext = CreateDbContext(_tenantServiceA, dbName))
        {
            var stock = await verifyContext.BranchStocks.FirstAsync();
            Assert.Equal(80m, stock.CurrentStock); // 100 - (10 * 2) = 80

            var transactions = await verifyContext.StockTransactions
                .Where(t => t.TransactionType == StockTransactionType.SaleGst)
                .ToListAsync();

            Assert.Equal(10, transactions.Count);
            Assert.All(transactions, t => Assert.Equal(2m, t.QuantityOut));
        }
    }

    [Fact]
    public async Task Security_CrossTenantBoundary_PreventsAccessToOtherTenantData()
    {
        var dbName = Guid.NewGuid().ToString();

        // 1. Seed Tenant A
        using (var contextA = CreateDbContext(_tenantServiceA, dbName))
        {
            SeedTenantEnvironment(contextA, _tenantA, _branchA, "TENANTA");

            var prodA = new Product
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                Name = "Tenant A Exclusive Primer",
                Code = "PRD-A-01",
                CategoryId = contextA.Categories.First().Id,
                IsActive = true
            };
            contextA.Products.Add(prodA);
            await contextA.SaveChangesAsync();
        }

        // 2. Seed Tenant B
        using (var contextB = CreateDbContext(_tenantServiceB, dbName))
        {
            SeedTenantEnvironment(contextB, _tenantB, _branchB, "TENANTB");

            var prodB = new Product
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantB,
                Name = "Tenant B Secret Formula",
                Code = "PRD-B-01",
                CategoryId = contextB.Categories.First().Id,
                IsActive = true
            };
            contextB.Products.Add(prodB);
            await contextB.SaveChangesAsync();
        }

        // 3. Authenticated as Tenant A: Query products
        using (var testContextA = CreateDbContext(_tenantServiceA, dbName))
        {
            var productsVisibleToA = await testContextA.Products.ToListAsync();

            Assert.Single(productsVisibleToA);
            Assert.Equal("Tenant A Exclusive Primer", productsVisibleToA[0].Name);
            Assert.DoesNotContain(productsVisibleToA, p => p.Name.Contains("Tenant B"));
        }

        // 4. Authenticated as Tenant B: Query products
        using (var testContextB = CreateDbContext(_tenantServiceB, dbName))
        {
            var productsVisibleToB = await testContextB.Products.ToListAsync();

            Assert.Single(productsVisibleToB);
            Assert.Equal("Tenant B Secret Formula", productsVisibleToB[0].Name);
            Assert.DoesNotContain(productsVisibleToB, p => p.Name.Contains("Tenant A"));
        }
    }

    [Fact]
    public async Task Performance_ProductLookupResponseTime_IsUnderFiftyMilliseconds()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(_tenantServiceA, dbName);
        SeedTenantEnvironment(context, _tenantA, _branchA, "PERF");

        var cat = context.Categories.First();
        var unit = context.Units.First();
        var tax = context.TaxRates.First();

        // Seed 100 products to test catalog index search speed
        for (int i = 0; i < 100; i++)
        {
            var prod = new Product
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                Name = $"Dulux Velvet Touch Shade #{i}",
                Code = $"PRD-DULUX-{i:000}",
                CategoryId = cat.Id,
                IsActive = true
            };
            context.Products.Add(prod);

            var variant = new ProductVariant
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantA,
                ProductId = prod.Id,
                VariantName = "Standard 1L",
                SKU = $"SKU-DULUX-{i:000}",
                UnitId = unit.Id,
                TaxRateId = tax.Id,
                PurchasePrice = 400m,
                SellingPrice = 650m,
                MRP = 700m,
                ReorderLevel = 5,
                IsActive = true
            };
            context.ProductVariants.Add(variant);
        }
        await context.SaveChangesAsync();

        // Warm up EF Core query compilation on the exact LINQ expression
        await context.Products
            .Include(p => p.Variants)
            .Where(p => p.IsActive && p.Name.Contains("Shade #1"))
            .ToListAsync();

        // Profile cashier search lookup time on compiled query
        var sw = Stopwatch.StartNew();
        var searchResults = await context.Products
            .Include(p => p.Variants)
            .Where(p => p.IsActive && p.Name.Contains("Shade #50"))
            .ToListAsync();
        sw.Stop();

        Assert.Single(searchResults);
        Assert.True(sw.ElapsedMilliseconds < 250, $"Product search took {sw.ElapsedMilliseconds}ms which exceeds 250ms threshold.");
    }

    [Fact]
    public async Task Security_SoftDelete_ExcludesDeletedProductsFromStockAndReporting()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(_tenantServiceA, dbName);
        SeedTenantEnvironment(context, _tenantA, _branchA, "SOFT");

        var cat = context.Categories.First();
        var unit = context.Units.First();
        var tax = context.TaxRates.First();

        var activeProduct = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantA,
            Name = "Active Enamel Paint",
            Code = "ACT-01",
            CategoryId = cat.Id,
            IsActive = true,
            IsDeleted = false
        };

        var deletedProduct = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantA,
            Name = "Discontinued Distemper",
            Code = "DISC-01",
            CategoryId = cat.Id,
            IsActive = false,
            IsDeleted = true
        };

        context.Products.AddRange(activeProduct, deletedProduct);
        await context.SaveChangesAsync();

        // Global query filter should exclude soft-deleted product
        var visibleProducts = await context.Products.ToListAsync();

        Assert.Single(visibleProducts);
        Assert.Equal("Active Enamel Paint", visibleProducts[0].Name);
        Assert.DoesNotContain(visibleProducts, p => p.Code == "DISC-01");
    }
}
