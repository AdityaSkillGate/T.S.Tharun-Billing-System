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

public class CustomerReceivableTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchA2Id = Guid.NewGuid(); // TSTP-VLG
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _cashierId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public CustomerReceivableTests()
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

        var tenant = new Tenant { Id = _tenantId, Name = "T.S. Sermaraj Enterprises", Code = "SERMARAJ" };

        var companyA = new Company
        {
            Id = _companyAId,
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var companyB = new Company
        {
            Id = _companyBId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech",
            GSTIN = "33EXLPS0720R2ZV",
            City = "Madurai",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchA1 = new Branch
        {
            Id = _branchA1Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            Name = "T.S. Tharun Paints – Sankarankovil",
            BranchCode = "TSTP-SKL",
            InvoicePrefix = "TSTP/SKL",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchA2 = new Branch
        {
            Id = _branchA2Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            Name = "T.S. Tharun Paints – Vennilingapuram",
            BranchCode = "TSTP-VLG",
            InvoicePrefix = "TSTP/VLG",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchB1 = new Branch
        {
            Id = _branchB1Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            Name = "UniTech – Madurai HO",
            BranchCode = "UT-MDU",
            InvoicePrefix = "UT/MDU",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR", AllowDecimals = true };
        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "PNT" };
        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 18%", RatePercentage = 18.00m, CgstRate = 9.00m, SgstRate = 9.00m };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchA2, branchB1);
        context.Units.Add(unit);
        context.Categories.Add(category);
        context.TaxRates.Add(taxRate18);

        var cashier = new AdityaPos.Core.Entities.Identity.User
        {
            Id = _cashierId,
            TenantId = _tenantId,
            Username = "cashier_ar",
            Email = "cashier@tharunpaints.com",
            FullName = "Billing Operator"
        };
        context.Users.Add(cashier);

        context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = _tenantId,
            IsGstRegistered = true,
            GSTIN = "33EXLPS0720R1ZW",
            IsTaxInclusivePricing = true,
            StateCode = "33",
            StateName = "Tamil Nadu"
        });

        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = false
        });

        context.SaveChanges();
        return context;
    }

    private async Task<ProductVariant> CreateVariantAsync(AppDbContext context, string name, decimal price, Guid branchId, decimal stockQty = 100m)
    {
        var category = await context.Categories.FirstAsync();
        var unit = await context.Units.FirstAsync();
        var taxRate = await context.TaxRates.FirstAsync();

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = name,
            Code = $"PRD-{Guid.NewGuid():N}"[..8].ToUpper(),
            CategoryId = category.Id,
            IsActive = true
        };

        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "Standard",
            SKU = $"SKU-{Guid.NewGuid():N}"[..8].ToUpper(),
            SellingPrice = price,
            PurchasePrice = price * 0.7m,
            UnitId = unit.Id,
            TaxRateId = taxRate.Id,
            IsActive = true
        };

        var branchStock = new BranchStock
        {
            TenantId = _tenantId,
            BranchId = branchId,
            CompanyId = context.Branches.First(b => b.Id == branchId).CompanyId,
            ProductId = product.Id,
            ProductVariantId = variant.Id,
            CurrentStock = stockQty,
            MinStockLevel = 5m
        };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);
        await context.SaveChangesAsync();

        return variant;
    }

    private async Task<Customer> CreateCustomerAsync(AppDbContext context, string name, decimal creditLimit = 50000m, int creditDays = 30, bool isBlocked = false)
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = $"CUST-{Guid.NewGuid():N}"[..8].ToUpper(),
            Name = name,
            Phone = "9876543210",
            CreditLimit = creditLimit,
            CreditDays = creditDays,
            IsCreditBlocked = isBlocked,
            OutstandingBalance = 0m,
            IsActive = true
        };

        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        return customer;
    }

    // 1. Credit sale creates InvoiceDebit in ledger and updates customer balance
    [Fact]
    public async Task CreditSale_CreatesInvoiceDebitInLedger_UpdatesCustomerOutstanding()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Apex Ultima 20L", 4000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "S. Murugan Contractors", 100000m, 30);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 4000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(8000m, sale.GrandTotal);
        Assert.Equal(0m, sale.PaidAmount);
        Assert.Equal(8000m, sale.BalanceDue);
        Assert.NotNull(sale.DueDate);

        var updatedCustomer = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(8000m, updatedCustomer!.OutstandingBalance);

        var ledgerEntry = await context.CustomerReceivableLedgers
            .FirstOrDefaultAsync(l => l.CustomerId == customer.Id && l.SaleId == sale.Id);

        Assert.NotNull(ledgerEntry);
        Assert.Equal(ReceivableEntryType.InvoiceDebit, ledgerEntry.EntryType);
        Assert.Equal(8000m, ledgerEntry.DebitAmount);
        Assert.Equal(0m, ledgerEntry.CreditAmount);
        Assert.Equal(8000m, ledgerEntry.RunningBalance);
        Assert.Equal(sale.InvoiceNumber, ledgerEntry.ReferenceNumber);
        Assert.Equal(_companyAId, ledgerEntry.CompanyId);
    }

    // 2. Credit sale requires registered customer (blocks walk-in)
    [Fact]
    public async Task CreditSale_RequiresRegisteredCustomer_BlocksWalkIn()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Thinner 5L", 500m, _branchA1Id);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = null, // Walk-in
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 500m }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            saleService.CheckoutSaleAsync(request, _cashierId));

        Assert.Contains("registered customer is required", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 3. Credit sale within credit limit passes
    [Fact]
    public async Task CreditSale_WithinCreditLimit_Passes()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Primer 10L", 2000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "K. Velu Painters", 10000m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 2000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);
        Assert.Equal(4000m, sale.GrandTotal);
        Assert.False(sale.IsCreditLimitOverridden);
    }

    // 4. Credit sale exceeding credit limit blocks without manager override
    [Fact]
    public async Task CreditSale_ExceedingCreditLimit_BlocksWithoutOverride()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Enamel 20L", 5000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Small Contractor", 3000m); // Limit is 3000

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 5000m }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            saleService.CheckoutSaleAsync(request, _cashierId));

        Assert.Contains("Credit limit exceeded", ex.Message);
        Assert.Contains("Manager override required", ex.Message);
    }

    // 5. Credit sale exceeding limit with manager override succeeds
    [Fact]
    public async Task CreditSale_ExceedingCreditLimit_WithManagerOverride_Succeeds()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Enamel 20L", 5000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Small Contractor", 3000m);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            IsCreditLimitOverride = true,
            CreditLimitOverrideReason = "Proprietor T.S. Sermaraj authorized credit extension",
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 5000m }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(5000m, sale.GrandTotal);
        Assert.True(sale.IsCreditLimitOverridden);
        Assert.Contains("Sermaraj", sale.CreditLimitOverrideReason);
        Assert.NotNull(sale.CreditLimitOverrideAt);
    }

    // 6. Blocked customer is prohibited from credit checkout
    [Fact]
    public async Task CreditSale_BlockedCustomer_ThrowsException()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Distemper 10kg", 800m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Defaulting Customer", 50000m, 30, isBlocked: true);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 800m }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            saleService.CheckoutSaleAsync(request, _cashierId));

        Assert.Contains("blocked from credit purchases", ex.Message);
    }

    // 7. Customer payment: full payment settles invoice and reduces customer outstanding
    [Fact]
    public async Task CustomerPayment_FullPayment_SettlesInvoiceAndReducesOutstanding()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Exterior Emulsion", 3000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "A. Kumar", 50000m);

        // 1. Issue credit invoice: ₹6,000
        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 3000m }
            }
        }, _cashierId);

        Assert.Equal(6000m, sale.BalanceDue);

        // 2. Receive payment of ₹6,000
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 6000m,
            PaymentMethod = PaymentMethodType.UPI,
            ReferenceNumber = "UPI987654321",
            Allocations = new List<PaymentInvoiceAllocationRequest>
            {
                new() { SaleId = sale.Id, AllocatedAmount = 6000m }
            }
        }, _cashierId);

        Assert.Equal(6000m, payment.Amount);
        Assert.Equal(6000m, payment.AllocatedAmount);
        Assert.Equal(0m, payment.UnallocatedAmount);
        Assert.Single(payment.Allocations);

        // Verify invoice balance due is now 0
        var refreshedSale = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(0m, refreshedSale!.BalanceDue);

        // Verify customer outstanding balance is now 0
        var refreshedCustomer = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(0m, refreshedCustomer!.OutstandingBalance);

        // Verify PaymentCredit entry in ledger
        var ledgerEntry = await context.CustomerReceivableLedgers
            .FirstOrDefaultAsync(l => l.CustomerPaymentId == payment.Id);

        Assert.NotNull(ledgerEntry);
        Assert.Equal(ReceivableEntryType.PaymentCredit, ledgerEntry.EntryType);
        Assert.Equal(6000m, ledgerEntry.CreditAmount);
        Assert.Equal(0m, ledgerEntry.RunningBalance);
    }

    // 8. Partial payment reduces invoice balance due and updates customer balance
    [Fact]
    public async Task CustomerPayment_PartialPayment_ReducesInvoiceBalanceDue()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Tractor Emulsion", 1500m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "S. Raja", 50000m);

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 1500m }
            }
        }, _cashierId);

        Assert.Equal(3000m, sale.BalanceDue);

        // Partial payment of 1,000
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 1000m,
            PaymentMethod = PaymentMethodType.Cash,
            Allocations = new List<PaymentInvoiceAllocationRequest>
            {
                new() { SaleId = sale.Id, AllocatedAmount = 1000m }
            }
        }, _cashierId);

        var refreshedSale = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(2000m, refreshedSale!.BalanceDue);

        var refreshedCustomer = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(2000m, refreshedCustomer!.OutstandingBalance);
    }

    // 9. Multi-invoice payment allocation
    [Fact]
    public async Task CustomerPayment_MultiInvoiceAllocation_AllocatesCorrectly()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Paint Can", 1000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Multi Contractor", 50000m);

        var sale1 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 1000m } }
        }, _cashierId);

        var sale2 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 3m, UnitPrice = 1000m } }
        }, _cashierId);

        // Sale1 due: 2000, Sale2 due: 3000. Customer total: 5000.
        // Pay 3500: 2000 to sale1, 1500 to sale2.
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 3500m,
            Allocations = new List<PaymentInvoiceAllocationRequest>
            {
                new() { SaleId = sale1.Id, AllocatedAmount = 2000m },
                new() { SaleId = sale2.Id, AllocatedAmount = 1500m }
            }
        }, _cashierId);

        Assert.Equal(2, payment.Allocations.Count);

        var refSale1 = await context.Sales.FindAsync(sale1.Id);
        var refSale2 = await context.Sales.FindAsync(sale2.Id);
        var refCust = await context.Customers.FindAsync(customer.Id);

        Assert.Equal(0m, refSale1!.BalanceDue);
        Assert.Equal(1500m, refSale2!.BalanceDue);
        Assert.Equal(1500m, refCust!.OutstandingBalance);
    }

    // 10. Excess payment creates unallocated advance
    [Fact]
    public async Task CustomerPayment_ExcessPayment_CreatesUnallocatedAdvance()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Primer 1L", 500m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Advancing Customer", 50000m);

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 500m } }
        }, _cashierId);

        // Bill is 1000. Customer pays 1500.
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 1500m,
            Allocations = new List<PaymentInvoiceAllocationRequest>
            {
                new() { SaleId = sale.Id, AllocatedAmount = 1000m }
            }
        }, _cashierId);

        Assert.Equal(1000m, payment.AllocatedAmount);
        Assert.Equal(500m, payment.UnallocatedAmount);

        var refSale = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(0m, refSale!.BalanceDue);

        var refCust = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(-500m, refCust!.OutstandingBalance); // Negative outstanding = net customer advance credit
    }

    // 11. Allocation cannot exceed invoice due balance
    [Fact]
    public async Task CustomerPayment_AllocationCannotExceedInvoiceDue()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Brush 4in", 200m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "C. Mani", 10000m);

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 200m } }
        }, _cashierId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
            {
                CustomerId = customer.Id,
                CompanyId = _companyAId,
                BranchId = _branchA1Id,
                Amount = 500m,
                Allocations = new List<PaymentInvoiceAllocationRequest>
                {
                    new() { SaleId = sale.Id, AllocatedAmount = 300m } // Exceeds 200m due
                }
            }, _cashierId));

        Assert.Contains("exceeds invoice", ex.Message);
    }

    // 12. Company AR Isolation: Prevents allocating payment for Company A to Company B invoice
    [Fact]
    public async Task CustomerPayment_CompanyARIsolation_PreventsCrossCompanyAllocation()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        // Branch A1 belongs to Company A (T.S. Tharun Paints)
        var variantA = await CreateVariantAsync(context, "Paints Item", 1000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Dual Business Customer", 50000m);

        var saleA = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variantA.Id, Quantity = 1m, UnitPrice = 1000m } }
        }, _cashierId);

        // Attempt to record payment intended for Company B (UniTech) but allocate to Company A's invoice
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
            {
                CustomerId = customer.Id,
                CompanyId = _companyBId, // UniTech
                BranchId = _branchB1Id,
                Amount = 1000m,
                Allocations = new List<PaymentInvoiceAllocationRequest>
                {
                    new() { SaleId = saleA.Id, AllocatedAmount = 1000m }
                }
            }, _cashierId));

        Assert.Contains("Company AR Isolation", ex.Message);
    }

    // 13. FIFO auto-allocation allocates to oldest invoices first
    [Fact]
    public async Task CustomerPayment_FIFOAutoAllocation_AllocatesOldestInvoicesFirst()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Wall Putty 40kg", 800m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Auto Alloc Customer", 50000m);

        // Sale 1: ₹800 (older)
        var sale1 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 800m } }
        }, _cashierId);

        // Sale 2: ₹1600 (newer)
        var sale2 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 800m } }
        }, _cashierId);

        // Customer pays 1200 with NO explicit allocations -> FIFO auto-allocation
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 1200m,
            Allocations = null // Auto-allocate
        }, _cashierId);

        Assert.Equal(1200m, payment.AllocatedAmount);
        Assert.Equal(0m, payment.UnallocatedAmount);

        var refSale1 = await context.Sales.FindAsync(sale1.Id);
        var refSale2 = await context.Sales.FindAsync(sale2.Id);

        Assert.Equal(0m, refSale1!.BalanceDue);   // 800 fully cleared
        Assert.Equal(1200m, refSale2!.BalanceDue); // 1600 - 400 = 1200
    }

    // 14. Payment reversal restores invoice balance and customer outstanding
    [Fact]
    public async Task PaymentReversal_RestoresInvoiceBalanceAndCustomerOutstanding()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Primer 4L", 1000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Reversal Customer", 50000m);

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m } }
        }, _cashierId);

        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 1000m,
            Allocations = new List<PaymentInvoiceAllocationRequest> { new() { SaleId = sale.Id, AllocatedAmount = 1000m } }
        }, _cashierId);

        var saleAfterPay = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(0m, saleAfterPay!.BalanceDue);

        // Reverse the payment
        var reversedPayment = await arService.ReverseCustomerPaymentAsync(payment.Id, new ReverseCustomerPaymentRequest
        {
            Reason = "Cheque dishonoured by bank"
        }, _cashierId);

        Assert.Equal(CustomerPaymentStatus.Reversed, reversedPayment.Status);
        Assert.NotNull(reversedPayment.ReversedAt);

        // Invoice balance due must be restored to 1000
        var saleAfterRev = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(1000m, saleAfterRev!.BalanceDue);

        // Customer outstanding balance must be restored to 1000
        var custAfterRev = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(1000m, custAfterRev!.OutstandingBalance);

        // Ledger must contain PaymentReversalDebit
        var reversalEntry = await context.CustomerReceivableLedgers
            .FirstOrDefaultAsync(l => l.CustomerPaymentId == payment.Id && l.EntryType == ReceivableEntryType.PaymentReversalDebit);

        Assert.NotNull(reversalEntry);
        Assert.Equal(1000m, reversalEntry.DebitAmount);
        Assert.Equal(1000m, reversalEntry.RunningBalance);
    }

    // 15. Reversing already reversed payment throws exception
    [Fact]
    public async Task PaymentReversal_AlreadyReversed_ThrowsException()
    {
        using var context = CreateDbContext();
        var arService = new CustomerReceivableService(context, _tenantService);

        var customer = await CreateCustomerAsync(context, "Double Reversal Test", 10000m);
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 500m
        }, _cashierId);

        await arService.ReverseCustomerPaymentAsync(payment.Id, new ReverseCustomerPaymentRequest { Reason = "Mistake" }, _cashierId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            arService.ReverseCustomerPaymentAsync(payment.Id, new ReverseCustomerPaymentRequest { Reason = "Again" }, _cashierId));

        Assert.Contains("already reversed", ex.Message);
    }

    // 16. Sales return credit reduces invoice balance due and customer balance
    [Fact]
    public async Task SalesReturn_CreditRefund_ReducesInvoiceBalanceAndCustomerOutstanding()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var variant = await CreateVariantAsync(context, "Tile Adhesive 20kg", 600m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "T. Shanmugam", 20000m);

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 5m, UnitPrice = 600m } }
        }, _cashierId);

        Assert.Equal(3000m, sale.BalanceDue);
        var custBeforeReturn = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(3000m, custBeforeReturn!.OutstandingBalance);

        // Return 1 bag (₹600) with Credit refund
        await saleService.CreateSalesReturnAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchA1Id,
            OriginalSaleId = sale.Id,
            RefundPaymentMethod = PaymentMethodType.Credit,
            Reason = "Defective packaging",
            Items = new List<SalesReturnItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 600m }
            }
        }, _cashierId);

        var saleAfterReturn = await context.Sales.FindAsync(sale.Id);
        Assert.Equal(2400m, saleAfterReturn!.BalanceDue);

        var custAfterReturn = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(2400m, custAfterReturn!.OutstandingBalance);

        // Ledger must contain ReturnCredit
        var returnEntry = await context.CustomerReceivableLedgers
            .FirstOrDefaultAsync(l => l.CustomerId == customer.Id && l.EntryType == ReceivableEntryType.ReturnCredit);

        Assert.NotNull(returnEntry);
        Assert.Equal(600m, returnEntry.CreditAmount);
        Assert.Equal(2400m, returnEntry.RunningBalance);
    }

    // 17. Customer statement produces reconciled opening and closing balances
    [Fact]
    public async Task CustomerStatement_CalculatesOpeningAndClosingBalancesAccurately()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Putty", 500m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Statement Customer", 50000m);

        // 1. Prior transaction (10 days ago): Bill of 1000
        var salePrior = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 500m } }
        }, _cashierId);

        // Manually adjust invoice date and ledger date to 10 days ago
        var ledgerPrior = await context.CustomerReceivableLedgers.FirstAsync(l => l.SaleId == salePrior.Id);
        ledgerPrior.EntryDate = DateTime.UtcNow.AddDays(-10);
        await context.SaveChangesAsync();

        // 2. Current period: Bill of 2000 (today)
        var saleToday = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 4m, UnitPrice = 500m } }
        }, _cashierId);

        // 3. Current period: Payment of 1500 (today)
        await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CustomerId = customer.Id,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Amount = 1500m
        }, _cashierId);

        // Statement from 5 days ago to tomorrow
        var statement = await arService.GetCustomerStatementAsync(
            customer.Id,
            _companyAId,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(1));

        Assert.Equal(1000m, statement.OpeningBalance); // From 10 days ago
        Assert.Equal(2000m, statement.TotalDebits);     // From today's sale
        Assert.Equal(1500m, statement.TotalCredits);    // From today's payment
        Assert.Equal(1500m, statement.ClosingBalance);   // 1000 + 2000 - 1500 = 1500
        Assert.Equal(2, statement.Entries.Count);
    }

    // 18. Receivables aging report categorizes open invoices into correct buckets
    [Fact]
    public async Task ReceivablesAgingReport_CategorizesInvoicesIntoCorrectBuckets()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variant = await CreateVariantAsync(context, "Aging Test Item", 1000m, _branchA1Id);
        var customer = await CreateCustomerAsync(context, "Aging Customer", 100000m);

        // Invoice 1: Current (10 days old) -> 1000m
        var sale1 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m } }
        }, _cashierId);
        var dbSale1 = await context.Sales.FindAsync(sale1.Id);
        dbSale1!.InvoiceDate = DateTime.UtcNow.AddDays(-10);

        // Invoice 2: 45 days old (31-60 bucket) -> 2000m
        var sale2 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 1000m } }
        }, _cashierId);
        var dbSale2 = await context.Sales.FindAsync(sale2.Id);
        dbSale2!.InvoiceDate = DateTime.UtcNow.AddDays(-45);

        // Invoice 3: 100 days old (90+ bucket) -> 3000m
        var sale3 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 3m, UnitPrice = 1000m } }
        }, _cashierId);
        var dbSale3 = await context.Sales.FindAsync(sale3.Id);
        dbSale3!.InvoiceDate = DateTime.UtcNow.AddDays(-100);

        await context.SaveChangesAsync();

        var report = await arService.GetReceivablesAgingReportAsync(_companyAId, null, DateTime.UtcNow);

        Assert.Equal(6000m, report.TotalReceivable);
        Assert.Equal(1000m, report.CurrentBucket);
        Assert.Equal(2000m, report.Bucket31To60);
        Assert.Equal(0m, report.Bucket61To90);
        Assert.Equal(3000m, report.BucketOver90);
        Assert.Single(report.CustomerRows);
    }

    // 19. AR Dashboard aggregates totals and company summaries
    [Fact]
    public async Task ARDashboard_AggregatesTotalsAndCompanySummaries()
    {
        using var context = CreateDbContext();
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        var variantA = await CreateVariantAsync(context, "Tharun Gloss 4L", 1200m, _branchA1Id);
        var variantB = await CreateVariantAsync(context, "UniTech Grout 10kg", 800m, _branchB1Id);

        var customer = await CreateCustomerAsync(context, "Dashboard Test Customer", 50000m);

        // Sale for Company A: 2400
        await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variantA.Id, Quantity = 2m, UnitPrice = 1200m } }
        }, _cashierId);

        // Sale for Company B: 800
        await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchB1Id,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variantB.Id, Quantity = 1m, UnitPrice = 800m } }
        }, _cashierId);

        var dashboard = await arService.GetArDashboardAsync();

        Assert.Equal(3200m, dashboard.TotalReceivables);
        Assert.Equal(2, dashboard.CompanySummaries.Count);

        var compASummary = dashboard.CompanySummaries.First(c => c.CompanyId == _companyAId);
        var compBSummary = dashboard.CompanySummaries.First(c => c.CompanyId == _companyBId);

        Assert.Equal(2400m, compASummary.TotalReceivable);
        Assert.Equal(800m, compBSummary.TotalReceivable);
    }
}
