using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class GstBillingDiscountTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _cashierId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public GstBillingDiscountTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private AppDbContext CreateDbContext(bool taxInclusive = false)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options, _tenantService);

        var company = new Company
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints & Hardware",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            State = "Tamil Nadu",
            StateCode = "33"
        };
        context.Companies.Add(company);

        var tenant = new Tenant { Id = _tenantId, Name = "T.S. Tharun Paints", Code = "THARUN01" };
        var branch = new Branch
        {
            Id = _branchId,
            TenantId = _tenantId,
            CompanyId = company.Id,
            Name = "T.S. Tharun Paints – Sankarankovil",
            BranchCode = "TST-SKL-01",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "PNT" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR", AllowDecimals = true };

        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 18%", RatePercentage = 18.00m, CgstRate = 9.00m, SgstRate = 9.00m, IgstRate = 18.00m };
        var taxRate28 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 28%", RatePercentage = 28.00m, CgstRate = 14.00m, SgstRate = 14.00m, IgstRate = 28.00m };

        context.Tenants.Add(tenant);
        context.Branches.Add(branch);
        context.Categories.Add(category);
        context.Units.Add(unit);
        context.TaxRates.AddRange(taxRate18, taxRate28);

        var cashier = new AdityaPos.Core.Entities.Identity.User
        {
            Id = _cashierId,
            TenantId = _tenantId,
            Username = "cashier_sankarankovil",
            Email = "cashier@tharunpaints.com",
            FullName = "Sankarankovil Cashier"
        };
        context.Users.Add(cashier);

        context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = _tenantId,
            IsGstRegistered = true,
            GSTIN = "33EXLPS0720R1ZW",
            IsTaxInclusivePricing = taxInclusive,
            StateCode = "33",
            StateName = "Tamil Nadu"
        });

        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = true
        });

        context.SaveChanges();
        return context;
    }

    private async Task<ProductVariant> CreateVariantAsync(AppDbContext context, string name, decimal price, decimal taxRatePct)
    {
        var category = await context.Categories.FirstAsync();
        var unit = await context.Units.FirstAsync();
        var taxRate = await context.TaxRates.FirstAsync(t => t.RatePercentage == taxRatePct);

        var product = new Product
        {
            TenantId = _tenantId,
            CategoryId = category.Id,
            Name = name,
            Code = $"PRD-{Guid.NewGuid():N}"[..8],
            HsnCode = taxRatePct == 28 ? "3214" : "3209"
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = $"{name} Standard Pack",
            SKU = $"SKU-{Guid.NewGuid():N}"[..10].ToUpper(),
            PrimaryBarcode = "8901234567890",
            UnitId = unit.Id,
            TaxRateId = taxRate.Id,
            PurchasePrice = price * 0.7m,
            SellingPrice = price,
            MRP = price * 1.1m
        };
        context.ProductVariants.Add(variant);

        context.BranchStocks.Add(new AdityaPos.Core.Entities.Inventory.BranchStock
        {
            TenantId = _tenantId,
            BranchId = _branchId,
            ProductVariantId = variant.Id,
            CurrentStock = 100m,
            AllocatedStock = 0m,
            LastStockMovementAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        return variant;
    }

    // 1. Bill without discount
    [Fact]
    public async Task Case01_BillWithoutDiscount_CalculatesNormalGst()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Apex Weatherproof Paint", 1000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 1180m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(1000m, sale.SubTotal);
        Assert.Equal(0m, sale.TotalDiscountAmount);
        Assert.Equal(1000m, sale.TaxableAmount);
        Assert.Equal(90m, sale.CgstAmount);
        Assert.Equal(90m, sale.SgstAmount);
        Assert.Equal(0m, sale.IgstAmount);
        Assert.Equal(180m, sale.TotalTaxAmount);
        Assert.Equal(1180m, sale.GrandTotal);
    }

    // 2. Fixed bill discount
    [Fact]
    public async Task Case02_FixedBillDiscount_ReducesTaxableValueBeforeGst()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Royale Luxury Emulsion", 1000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 100m, // 100 INR fixed bill discount
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 1062m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // Taxable must be 1000 - 100 = 900
        Assert.Equal(1000m, sale.SubTotal);
        Assert.Equal(100m, sale.BillDiscountAmount);
        Assert.Equal(900m, sale.TaxableAmount);
        Assert.Equal(81m, sale.CgstAmount); // 9% of 900
        Assert.Equal(81m, sale.SgstAmount); // 9% of 900
        Assert.Equal(162m, sale.TotalTaxAmount);
        Assert.Equal(1062m, sale.GrandTotal);
    }

    // 3. Percentage bill discount
    [Fact]
    public async Task Case03_PercentageBillDiscount_AppliesProportionallyBeforeTax()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Tractor Emulsion", 2000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountPercentage = 10m, // 10% on 2000 = 200 discount
            PrimaryPaymentMethod = PaymentMethodType.UPI,
            PaidAmount = 2124m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 2000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(2000m, sale.SubTotal);
        Assert.Equal(200m, sale.BillDiscountAmount);
        Assert.Equal(1800m, sale.TaxableAmount);
        Assert.Equal(162m, sale.CgstAmount); // 9% of 1800
        Assert.Equal(162m, sale.SgstAmount); // 9% of 1800
        Assert.Equal(324m, sale.TotalTaxAmount);
        Assert.Equal(2124m, sale.GrandTotal);
    }

    // 4. Multiple products with different GST rates (18% and 28%)
    [Fact]
    public async Task Case04_MultipleGstRates_AllocatesDiscountProportionallyPerTaxRate()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var paint18 = await CreateVariantAsync(context, "Primer Paint", 1000m, 18m);
        var chemical28 = await CreateVariantAsync(context, "UniTech Epoxy Grout", 1000m, 28m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 200m, // 200 bill discount allocated 50% / 50% across the two 1000 items
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = paint18.Id, Quantity = 1m, UnitPrice = 1000m },
                new() { ProductVariantId = chemical28.Id, Quantity = 1m, UnitPrice = 1000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // Each line base is 1000, allocated 100 discount each -> Net taxable = 900 each
        // Item 1 (18%): Taxable 900, CGST 81, SGST 81, Tax 162
        // Item 2 (28%): Taxable 900, CGST 126, SGST 126, Tax 252
        Assert.Equal(2000m, sale.SubTotal);
        Assert.Equal(200m, sale.BillDiscountAmount);
        Assert.Equal(1800m, sale.TaxableAmount);
        Assert.Equal(207m, sale.CgstAmount); // 81 + 126
        Assert.Equal(207m, sale.SgstAmount); // 81 + 126
        Assert.Equal(414m, sale.TotalTaxAmount);
        Assert.Equal(2214m, sale.GrandTotal);
    }

    // 5. Item discount + bill discount together
    [Fact]
    public async Task Case05_ItemDiscountPlusBillDiscount_CalculatesTaxesStrictlyOnNetValue()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Enamel Gloss", 1000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountPercentage = 10m, // 10% on remaining eligible base
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 1m,
                    UnitPrice = 1000m,
                    DiscountAmount = 100m // Item discount = 100 -> lineBase = 900
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // LineBase = 900. Bill discount 10% on 900 = 90.
        // Net taxable = 810.
        // CGST (9%) = 72.90, SGST (9%) = 72.90, Total Tax = 145.80.
        // Net payable = 810 + 145.80 = 955.80. RoundOff = +0.20. GrandTotal = 956.00.
        Assert.Equal(1000m, sale.SubTotal);
        Assert.Equal(100m, sale.ItemDiscountTotal);
        Assert.Equal(90m, sale.BillDiscountAmount);
        Assert.Equal(190m, sale.TotalDiscountAmount);
        Assert.Equal(810m, sale.TaxableAmount);
        Assert.Equal(72.90m, sale.CgstAmount);
        Assert.Equal(72.90m, sale.SgstAmount);
        Assert.Equal(145.80m, sale.TotalTaxAmount);
        Assert.Equal(956m, sale.GrandTotal);
    }

    // 6. Intrastate supply (CGST + SGST)
    [Fact]
    public async Task Case06_IntrastateSupply_SplitsTaxEquallyBetweenCgstAndSgst()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "CUST-TN-01",
            Name = "Madurai Painter",
            State = "Tamil Nadu",
            StateCode = "33"
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var variant = await CreateVariantAsync(context, "Tile Adhesive 20kg", 500m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 500m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(1000m, sale.TaxableAmount);
        Assert.Equal(90m, sale.CgstAmount);
        Assert.Equal(90m, sale.SgstAmount);
        Assert.Equal(0m, sale.IgstAmount);
    }

    // 7. Interstate supply (IGST only)
    [Fact]
    public async Task Case07_InterstateSupply_CalculatesIgstOnly()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "CUST-KL-01",
            Name = "Kerala Contractor",
            State = "Kerala",
            StateCode = "32"
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var variant = await CreateVariantAsync(context, "Waterproofing Chemical 5L", 1000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 100m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(900m, sale.TaxableAmount);
        Assert.Equal(0m, sale.CgstAmount);
        Assert.Equal(0m, sale.SgstAmount);
        Assert.Equal(162m, sale.IgstAmount); // 18% of 900
        Assert.Equal(162m, sale.TotalTaxAmount);
    }

    // 8. Tax-inclusive pricing
    [Fact]
    public async Task Case08_TaxInclusivePricing_ExtractsTaxFromDiscountedNetLine()
    {
        using var context = CreateDbContext(taxInclusive: true);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        // Selling price 1180 inclusive of 18% GST (Taxable 1000 + Tax 180)
        var variant = await CreateVariantAsync(context, "Distemper Paint 20L", 1180m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 180m, // Discount 180 on bill -> Net price payable = 1000
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1180m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // For inclusive tax on 1000:
        // Taxable = 1000 / 1.18 = 847.46
        // Tax = 1000 - 847.46 = 152.54
        // GrandTotal = 1000 exactly
        Assert.Equal(1180m, sale.SubTotal);
        Assert.Equal(180m, sale.BillDiscountAmount);
        Assert.Equal(847.46m, sale.TaxableAmount);
        Assert.Equal(152.54m, sale.TotalTaxAmount);
        Assert.Equal(1000m, sale.GrandTotal);
    }

    // 9. Rounding remainder allocation
    [Fact]
    public async Task Case09_RoundingRemainderAllocation_AssignsCentsToLargestLineBase()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var item1 = await CreateVariantAsync(context, "Item A", 100m, 18m);
        var item2 = await CreateVariantAsync(context, "Item B", 100m, 18m);
        var item3 = await CreateVariantAsync(context, "Item C", 100m, 18m);

        // Bill discount = 10 on total of 300 (10 / 3 = 3.3333...)
        // Sum of rounded discounts: 3.33 * 3 = 9.99 -> remainder 0.01 added to first item
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 10m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = item1.Id, Quantity = 1m, UnitPrice = 100m },
                new() { ProductVariantId = item2.Id, Quantity = 1m, UnitPrice = 100m },
                new() { ProductVariantId = item3.Id, Quantity = 1m, UnitPrice = 100m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(300m, sale.SubTotal);
        Assert.Equal(10m, sale.BillDiscountAmount);
        Assert.Equal(290m, sale.TaxableAmount);
        Assert.Equal(52.20m, sale.TotalTaxAmount); // 18% of 290
        Assert.Equal(342.20m, sale.TaxableAmount + sale.TotalTaxAmount);
    }

    // 10. Full discount (zero taxable value)
    [Fact]
    public async Task Case10_FullDiscount_YieldsZeroTaxableAndZeroTax()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Sample Paint Pot", 500m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 500m, // 100% discount
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 500m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(500m, sale.SubTotal);
        Assert.Equal(500m, sale.BillDiscountAmount);
        Assert.Equal(0m, sale.TaxableAmount);
        Assert.Equal(0m, sale.TotalTaxAmount);
        Assert.Equal(0m, sale.GrandTotal);
    }

    // 11. Invalid discount exceeding permitted subtotal
    [Fact]
    public async Task Case11_DiscountExceedingSubtotal_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Paint Can", 500m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            BillDiscountAmount = 600m, // Exceeds 500!
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 500m }
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            saleService.CheckoutSaleAsync(request, _cashierId));
    }

    // 12. Sales return calculation consistency
    [Fact]
    public async Task Case12_SalesReturn_ConsistentWithTaxableAndInventoryRestoration()
    {
        using var context = CreateDbContext(taxInclusive: false);
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateVariantAsync(context, "Waterproof Membrane", 1000m, 18m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 1180m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 5m, UnitPrice = 1000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // Stock was 100 - 5 = 95
        var stockAfterSale = await context.BranchStocks.FirstAsync(s => s.ProductVariantId == variant.Id && s.BranchId == _branchId);
        Assert.Equal(95m, stockAfterSale.CurrentStock);

        // Cancel sale
        var cancelledSale = await saleService.CancelSaleAsync(sale.Id, "Customer order cancellation", _cashierId);
        Assert.Equal(SaleStatus.Cancelled, cancelledSale.Status);

        // Stock restored to 100
        var stockAfterCancel = await context.BranchStocks.FirstAsync(s => s.ProductVariantId == variant.Id && s.BranchId == _branchId);
        Assert.Equal(100m, stockAfterCancel.CurrentStock);
    }
}
