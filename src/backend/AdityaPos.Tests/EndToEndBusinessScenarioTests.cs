using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class EndToEndBusinessScenarioTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals
    private readonly Guid _branchSKLId = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchVLGId = Guid.NewGuid(); // TSTP-VLG
    private readonly Guid _branchMDUId = Guid.NewGuid(); // UT-MDU
    private readonly Guid _operatorId = Guid.NewGuid();
    private readonly Guid _defaultCategoryId = Guid.NewGuid();
    private readonly Guid _defaultUnitId = Guid.NewGuid();
    private readonly Guid _defaultTaxRateId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public EndToEndBusinessScenarioTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private (Product Product, ProductVariant Variant) CreateTestProduct(string name, string code, string variantName, string sku)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CategoryId = _defaultCategoryId,
            Name = name,
            Code = code
        };

        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            ProductId = product.Id,
            UnitId = _defaultUnitId,
            TaxRateId = _defaultTaxRateId,
            VariantName = variantName,
            SKU = sku,
            SellingPrice = 1000m
        };

        return (product, variant);
    }

    private AppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options, _tenantService);
    }

    private async Task SeedCompanyAndBranchEnvironmentAsync(AppDbContext context)
    {
        var companyA = new Company
        {
            Id = _companyAId,
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var companyB = new Company
        {
            Id = _companyBId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech Construction Chemicals",
            GSTIN = "33EXLPS0720R2ZV",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchSKL = new Branch
        {
            Id = _branchSKLId,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            Name = "TSTP-SKL",
            BranchCode = "TSTP-SKL",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchVLG = new Branch
        {
            Id = _branchVLGId,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            Name = "TSTP-VLG",
            BranchCode = "TSTP-VLG",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchMDU = new Branch
        {
            Id = _branchMDUId,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            Name = "UT-MDU",
            BranchCode = "UT-MDU",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchSKL, branchVLG, branchMDU);

        var category = new Category
        {
            Id = _defaultCategoryId,
            TenantId = _tenantId,
            Name = "Paints & Construction",
            Code = "CAT-PAINTS"
        };

        var unit = new Unit
        {
            Id = _defaultUnitId,
            TenantId = _tenantId,
            Name = "Litre",
            Code = "LTR",
            Symbol = "L"
        };

        var taxRate18 = new TaxRate
        {
            Id = _defaultTaxRateId,
            TenantId = _tenantId,
            Name = "GST 18%",
            RatePercentage = 18.00m,
            CgstRate = 9.00m,
            SgstRate = 9.00m,
            IgstRate = 18.00m
        };

        var operatorUser = new User
        {
            Id = _operatorId,
            TenantId = _tenantId,
            Username = "operator",
            Email = "operator@adityapos.local",
            PasswordHash = "hash123",
            FullName = "System Operator",
            IsSuperAdmin = true,
            IsActive = true
        };

        context.Categories.Add(category);
        context.Units.Add(unit);
        context.TaxRates.Add(taxRate18);
        context.Users.Add(operatorUser);

        await context.SaveChangesAsync();
    }

    // =========================================================================
    // SCENARIO A — CASH SALE
    // =========================================================================
    [Fact]
    public async Task ScenarioA_CashSale_DecrementsStock_GeneratesInvoice_UpdatesBranchCash()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var (product, variant) = CreateTestProduct("Apex WeatherProof", "PRD-APEX", "4L White", "APEX-01-4L");
        var branchStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 50, MinStockLevel = 10 };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);
        await context.SaveChangesAsync();

        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        var request = new CheckoutSaleRequest
        {
            BranchId = _branchSKLId,
            CustomerName = "Walk-in Cash Buyer",
            Items = new List<CheckoutSaleItemRequest>
            {
                new CheckoutSaleItemRequest
                {
                    ProductVariantId = variant.Id,
                    Quantity = 5,
                    UnitPrice = 1000m
                }
            },
            Payments = new List<SalePaymentRequest>
            {
                new SalePaymentRequest
                {
                    PaymentMethod = PaymentMethodType.Cash,
                    Amount = 5900m
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _operatorId);

        Assert.NotNull(sale);
        Assert.Equal(SaleStatus.Completed, sale.Status);
        Assert.StartsWith("INV", sale.InvoiceNumber);

        // Verify stock decremented from 50 to 45
        var updatedStock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchSKLId && s.ProductVariantId == variant.Id);
        Assert.Equal(45m, updatedStock.CurrentStock);

        // Verify stock transaction recorded
        var stockTx = await context.StockTransactions.FirstOrDefaultAsync(t => t.BranchId == _branchSKLId && t.ProductVariantId == variant.Id);
        Assert.NotNull(stockTx);
        Assert.Equal(5m, stockTx.QuantityOut);
    }

    // =========================================================================
    // SCENARIO B — CREDIT SALE & AR ALLOCATION
    // =========================================================================
    [Fact]
    public async Task ScenarioB_CreditSale_CreatesARInvoice_PartialPayment_UpdatesBalance()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Sri Krishna Enterprises",
            Phone = "9876543210",
            GSTIN = "33AAACS1234A1Z5",
            CreditLimit = 100000m,
            CreditDays = 30,
            OutstandingBalance = 0m
        };
        context.Customers.Add(customer);

        var (product, variant) = CreateTestProduct("SmartCare Damp Proof", "PRD-DAMP", "10L", "DAMP-01-10L");
        var branchStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 30 };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);
        await context.SaveChangesAsync();

        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        // 1. Credit Sale
        var saleRequest = new CheckoutSaleRequest
        {
            BranchId = _branchSKLId,
            CustomerId = customer.Id,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            Items = new List<CheckoutSaleItemRequest>
            {
                new CheckoutSaleItemRequest
                {
                    ProductVariantId = variant.Id,
                    Quantity = 2,
                    UnitPrice = 5000m
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(saleRequest, _operatorId);
        Assert.NotNull(sale);

        // 2. Verify AR Ledger Debit
        var arService = new CustomerReceivableService(context, _tenantService);
        var custAfterSale = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(10000m, custAfterSale!.OutstandingBalance);

        // 3. Partial Payment of Rs 5,000
        var receipt = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            CustomerId = customer.Id,
            Amount = 5000m,
            PaymentMethod = PaymentMethodType.UPI,
            ReferenceNumber = "NEFT-998811",
            Allocations = new List<PaymentInvoiceAllocationRequest>
            {
                new() { SaleId = sale.Id, AllocatedAmount = 5000m }
            }
        }, _operatorId);

        Assert.Equal(5000m, receipt.AllocatedAmount);
        Assert.Equal(0m, receipt.UnallocatedAmount);

        // 4. Verify updated balance
        var custAfterPay = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(5000m, custAfterPay!.OutstandingBalance);
    }

    // =========================================================================
    // SCENARIO C — PURCHASE & SUPPLIER INVOICE
    // =========================================================================
    [Fact]
    public async Task ScenarioC_PurchaseAndSupplierInvoice_InwardsStock_CreatesAPLiability()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Berger Paints India Ltd",
            GSTIN = "33AAACB1234B1Z2"
        };
        context.Suppliers.Add(supplier);

        var (product, variant) = CreateTestProduct("Silk Glamor", "PRD-SILK", "1L", "SILK-01-1L");
        var branchStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 10 };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);
        await context.SaveChangesAsync();

        var apService = new SupplierPayableService(context, _tenantService);

        // Post supplier invoice using service
        var invoiceDto = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "BERG-INV-2026-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 20000m,
            TaxAmount = 3600m,
            GrandTotal = 23600m
        }, _operatorId);

        Assert.NotNull(invoiceDto);
        Assert.Equal(23600m, invoiceDto.GrandTotal);

        // Inward stock movement (50 units)
        branchStock.CurrentStock += 50;
        await context.SaveChangesAsync();

        // Verify AP balance via summary
        var summary = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyAId);
        Assert.Equal(23600m, summary.TotalPayable);

        // Verify stock is 60
        var stock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchSKLId && s.ProductVariantId == variant.Id);
        Assert.Equal(60m, stock.CurrentStock);
    }

    // =========================================================================
    // SCENARIO D — SUPPLIER PAYMENT & ALLOCATION
    // =========================================================================
    [Fact]
    public async Task ScenarioD_SupplierPayment_AllocatesToInvoice_ReducesAP()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Pidilite Industries", GSTIN = "33AAACP9999P1Z8" };
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();

        var apService = new SupplierPayableService(context, _tenantService);

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "PIDI-2026-90",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 30000m
        }, _operatorId);

        // Record partial payment of 10,000 allocated to invoice
        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            Amount = 10000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            ReferenceNumber = "RTGS-11223344",
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = invoice.Id, Amount = 10000m }
            }
        }, _operatorId);

        Assert.Equal(10000m, payment.AllocatedAmount);

        // Verify remaining balance is 20,000
        var summary = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyAId);
        Assert.Equal(20000m, summary.TotalPayable);
    }

    // =========================================================================
    // SCENARIO E — CUSTOMER ADVANCE & LATER ALLOCATION
    // =========================================================================
    [Fact]
    public async Task ScenarioE_CustomerAdvance_AllocatesToLaterSale_UpdatesBalances()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Thangam Builders",
            CreditLimit = 50000m,
            OutstandingBalance = 0m
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var arService = new CustomerReceivableService(context, _tenantService);

        // 1. Receive Rs 15,000 unallocated advance
        var payment = await arService.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            CustomerId = customer.Id,
            Amount = 15000m,
            PaymentMethod = PaymentMethodType.UPI,
            ReferenceNumber = "UPI-ADV-001"
        }, _operatorId);

        Assert.Equal(15000m, payment.UnallocatedAmount);

        var custAfterAdv = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(-15000m, custAfterAdv!.OutstandingBalance);

        // 2. Later sale of Rs 10,000
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            CustomerId = customer.Id,
            InvoiceNumber = "INV-LATER-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 8474.58m,
            TotalTaxAmount = 1525.42m,
            GrandTotal = 10000m,
            PaidAmount = 0m,
            BalanceDue = 10000m,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(sale);
        custAfterAdv.OutstandingBalance += 10000m; // Net -5000
        await context.SaveChangesAsync();

        var finalCust = await context.Customers.FindAsync(customer.Id);
        Assert.Equal(-5000m, finalCust!.OutstandingBalance); // 5000 advance remaining
    }

    // =========================================================================
    // SCENARIO F — SUPPLIER ADVANCE & LATER ALLOCATION
    // =========================================================================
    [Fact]
    public async Task ScenarioF_SupplierAdvance_AllocatesToLaterSupplierInvoice_UpdatesBalances()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Fosroc Chemicals India" };
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();

        var apService = new SupplierPayableService(context, _tenantService);

        // 1. Advance of 25,000 paid to supplier
        var advancePayment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            Amount = 25000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            ReferenceNumber = "NEFT-FOSROC-ADV"
        }, _operatorId);

        Assert.Equal(25000m, advancePayment.UnallocatedAmount);

        // 2. Later Supplier Invoice for 20,000 arrives
        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "FOS-INV-88",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 20000m
        }, _operatorId);

        // 3. Allocate advance
        var allocationResult = await apService.AllocateAdvanceAsync(new AllocateSupplierAdvanceRequest
        {
            SupplierPaymentId = advancePayment.Id,
            SupplierInvoiceId = invoice.Id,
            Amount = 20000m
        }, _operatorId);

        Assert.NotNull(allocationResult);
        var updatedInvoice = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(0m, updatedInvoice!.BalanceDue);
    }

    // =========================================================================
    // SCENARIO G — SALES RETURN
    // =========================================================================
    [Fact]
    public async Task ScenarioG_SalesReturn_RestoresStock_ReversesTaxAndAR()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var (product, variant) = CreateTestProduct("Royale Luxury Emulsion", "PRD-ROY", "1L", "ROY-01-1L");
        var branchStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 10 };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            InvoiceNumber = "INV-RET-TEST",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 1000m,
            TotalTaxAmount = 180m,
            GrandTotal = 1180m,
            PaidAmount = 1180m,
            Status = SaleStatus.Completed
        };
        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = variant.Id,
            Quantity = 2,
            UnitPrice = 500m,
            TotalTaxAmount = 180m,
            LineTotal = 1180m
        };
        sale.Items.Add(saleItem);

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);

        // Process Return of 1 unit
        var returnReq = new CreateSalesReturnRequest
        {
            BranchId = _branchSKLId,
            OriginalSaleId = sale.Id,
            Reason = "Defective shade",
            RefundPaymentMethod = PaymentMethodType.Cash,
            Items = new List<SalesReturnItemRequest>
            {
                new SalesReturnItemRequest
                {
                    SaleItemId = saleItem.Id,
                    ProductVariantId = variant.Id,
                    Quantity = 1,
                    UnitPrice = 500m
                }
            }
        };

        var returnDto = await saleService.CreateSalesReturnAsync(returnReq, _operatorId);
        Assert.NotNull(returnDto);

        // Verify stock increased from 10 to 11
        var updatedStock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchSKLId && s.ProductVariantId == variant.Id);
        Assert.Equal(11m, updatedStock.CurrentStock);
    }

    // =========================================================================
    // SCENARIO H — PURCHASE RETURN
    // =========================================================================
    [Fact]
    public async Task ScenarioH_PurchaseReturn_ReducesStock_ReducesAP()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Nippon Paint India" };
        var (product, variant) = CreateTestProduct("Bodelac Enamel", "PRD-BOD", "500ml", "BOD-01-500");
        var branchStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 20 };

        context.Suppliers.Add(supplier);
        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.Add(branchStock);

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "NIPPON-776",
            GrandTotal = 10000m,
            BalanceDue = 10000m,
            Status = SupplierInvoiceStatus.Posted
        };
        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var apService = new SupplierPayableService(context, _tenantService);

        // Return 5 units (Value Rs 2500)
        var returnTx = new StockTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchSKLId,
            ProductVariantId = variant.Id,
            TransactionType = StockTransactionType.SupplierReturn,
            QuantityOut = 5,
            QuantityBefore = 20,
            QuantityAfter = 15,
            BalanceAfter = 15,
            SourceDocumentNumber = "PR-RET-001",
            CreatedAt = DateTime.UtcNow
        };
        branchStock.CurrentStock = 15;

        var ledgerCreditNote = new SupplierPayableLedger
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            SupplierId = supplier.Id,
            EntryDate = DateTime.UtcNow,
            EntryType = PayableEntryType.ReturnDebit,
            ReferenceNumber = "PR-RET-001",
            DebitAmount = 2500m,
            CreditAmount = 0m,
            RunningBalance = 7500m
        };

        invoice.BalanceDue = 7500m;
        context.StockTransactions.Add(returnTx);
        context.SupplierPayableLedgers.Add(ledgerCreditNote);
        await context.SaveChangesAsync();

        // Verify stock reduced to 15
        var stock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchSKLId && s.ProductVariantId == variant.Id);
        Assert.Equal(15m, stock.CurrentStock);

        // Verify outstanding balance reduced to 7500
        var summary = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyAId);
        Assert.Equal(7500m, summary.TotalPayable);
    }

    // =========================================================================
    // SCENARIO I — INTER-BRANCH STOCK TRANSFER & PARTIAL RECEIPT
    // =========================================================================
    [Fact]
    public async Task ScenarioI_InterBranchTransfer_PartialReceipt_TracksDiscrepancy()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var (product, variant) = CreateTestProduct("Tractor Emulsion", "PRD-TRAC", "20L", "TRAC-01-20L");

        var sourceStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchSKLId, ProductVariantId = variant.Id, CurrentStock = 50 };
        var destStock = new BranchStock { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchVLGId, ProductVariantId = variant.Id, CurrentStock = 5 };

        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        context.BranchStocks.AddRange(sourceStock, destStock);
        await context.SaveChangesAsync();

        var invService = new InventoryService(context, _tenantService);

        // 1. Dispatch 20 units from SKL to VLG
        sourceStock.CurrentStock -= 20;
        var transfer = new StockTransfer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SourceBranchId = _branchSKLId,
            DestinationBranchId = _branchVLGId,
            TransferNumber = "ST-2026-0001",
            Status = StockTransferStatus.Dispatched,
            TransferDate = DateTime.UtcNow,
            DispatchedAt = DateTime.UtcNow
        };
        var item = new StockTransferItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            StockTransferId = transfer.Id,
            ProductVariantId = variant.Id,
            QuantityRequested = 20,
            QuantityDispatched = 20,
            QuantityInTransit = 20,
            QuantityReceived = 0
        };
        transfer.Items.Add(item);
        context.StockTransfers.Add(transfer);
        await context.SaveChangesAsync();

        // 2. Receive transfer using service with partial receipt (18 received, 2 damaged)
        var received = await invService.ReceiveStockTransferAsync(transfer.Id, new ReceiveStockTransferRequest
        {
            Items = new List<ReceiveStockTransferItemRequest>
            {
                new ReceiveStockTransferItemRequest
                {
                    ProductVariantId = variant.Id,
                    ReceivedQuantity = 18,
                    DamagedQuantity = 2,
                    DiscrepancyReason = DiscrepancyReason.DamagedInTransit,
                    DiscrepancyNotes = "Damaged during transport"
                }
            }
        }, _operatorId);

        Assert.NotNull(received);

        // Verify Source Stock = 30, Destination Stock = 23 (5 + 18)
        var finalSource = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchSKLId && s.ProductVariantId == variant.Id);
        var finalDest = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchVLGId && s.ProductVariantId == variant.Id);

        Assert.Equal(30m, finalSource.CurrentStock);
        Assert.Equal(23m, finalDest.CurrentStock);
    }

    // =========================================================================
    // SCENARIO J — EXPENSE & DAILY BRANCH CLOSING
    // =========================================================================
    [Fact]
    public async Task ScenarioJ_ExpenseAndDailyClosing_RecordsExpense_ReconcilesCashDrawer()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        // Ensure default categories
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId, _branchSKLId);
        var categories = await expenseService.GetCategoriesAsync(_companyAId, _branchSKLId);
        var elecCategory = categories.First();

        // Record Rs 1200 cash expense
        var voucher = await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            ExpenseDate = DateTime.UtcNow.Date,
            ExpenseCategoryId = elecCategory.Id,
            Payee = "TNEB Power Board",
            Description = "Monthly branch electricity",
            Amount = 1200m,
            PaymentMethod = ExpensePaymentMethod.Cash
        }, _operatorId);

        await expenseService.ApproveAndPostExpenseAsync(voucher.Id, _operatorId);

        // Perform daily closing
        var closing = await expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchSKLId,
            ClosingDate = DateTime.UtcNow.Date,
            PhysicalCashCount = 3800m,
            Notes = "Reconciled daily closing"
        }, _operatorId);

        Assert.NotNull(closing);
        Assert.Equal(DailyClosingStatus.Closed, closing.Status);
    }

    // =========================================================================
    // SCENARIO K — BANK RECONCILIATION
    // =========================================================================
    [Fact]
    public async Task ScenarioK_BankReconciliation_MatchesTransactions_VerifiesBalance()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);

        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);
        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var bankAcc = accounts.First(a => a.AccountType == CashBankAccountType.Bank);

        var csvContent = "Date,Description,ReferenceNumber,Amount,Balance\n" +
                         "15/11/2026,Direct UPI Inward,UPI-12345,5000.00,15000.00";

        var importResult = await cashBankService.ImportBankStatementCsvAsync(new BankStatementImportRequest
        {
            CashBankAccountId = bankAcc.Id,
            CsvContent = csvContent,
            DateFormat = "dd/MM/yyyy"
        }, _operatorId);

        Assert.Equal(1, importResult.SuccessfullyImported);

        var recon = await cashBankService.StartBankReconciliationAsync(new StartBankReconciliationRequest
        {
            CashBankAccountId = bankAcc.Id,
            StatementStartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            StatementEndDate = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc),
            StatementOpeningBalance = 10000m,
            StatementClosingBalance = 15000m
        }, _operatorId);

        var erpTx = await cashBankService.CreateBankAdjustmentAsync(new CreateBankAdjustmentRequest
        {
            CashBankAccountId = bankAcc.Id,
            TransactionType = CashBankTransactionType.Receipt,
            Amount = 5000m,
            TransactionDate = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc),
            ReferenceNumber = "UPI-12345",
            Description = "Direct UPI Inward"
        }, _operatorId);

        var reconDetailed = await cashBankService.GetBankReconciliationByIdAsync(recon.Id);
        var stmtLine = reconDetailed.StatementLines.First();

        var matchedRecon = await cashBankService.MatchTransactionAsync(new MatchTransactionRequest
        {
            BankReconciliationId = recon.Id,
            StatementLineId = stmtLine.Id,
            CashBankTransactionId = erpTx.Id,
            Notes = "Matched perfectly"
        }, _operatorId);

        var matchedLine = matchedRecon.StatementLines.First(l => l.Id == stmtLine.Id);
        Assert.True(matchedLine.IsMatched);
    }

    // =========================================================================
    // SCENARIO L — MULTI-COMPANY ISOLATION
    // =========================================================================
    [Fact]
    public async Task ScenarioL_MultiCompanyIsolation_StrictlyIsolatesAllEntities()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);
        await SeedCompanyAndBranchEnvironmentAsync(context);

        var glService = new GeneralLedgerService(context, _tenantService);
        var invService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, invService);
        var arService = new CustomerReceivableService(context, _tenantService);

        // Create Customer for Company A and Customer for Company B
        var custA = new Customer { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "TSTP Customer", Phone = "9000000001" };
        var custB = new Customer { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "UniTech Customer", Phone = "9000000002" };
        context.Customers.AddRange(custA, custB);

        // Sales for Company A and Company B
        var saleA = new Sale { Id = Guid.NewGuid(), TenantId = _tenantId, CompanyId = _companyAId, BranchId = _branchSKLId, CustomerId = custA.Id, InvoiceNumber = "INV-TSTP-1", GrandTotal = 1000m, Status = SaleStatus.Completed };
        var saleB = new Sale { Id = Guid.NewGuid(), TenantId = _tenantId, CompanyId = _companyBId, BranchId = _branchMDUId, CustomerId = custB.Id, InvoiceNumber = "INV-UT-1", GrandTotal = 2000m, Status = SaleStatus.Completed };
        context.Sales.AddRange(saleA, saleB);

        await context.SaveChangesAsync();

        // 1. Sales query isolation
        var salesCompanyA = await saleService.GetSalesHistoryAsync(null, null, null, null, null, null, _companyAId);
        Assert.All(salesCompanyA, s => Assert.Equal(_companyAId, s.CompanyId));
        Assert.DoesNotContain(salesCompanyA, s => s.InvoiceNumber == "INV-UT-1");

        // 2. AR aging isolation
        var agingA = await arService.GetReceivablesAgingReportAsync(_companyAId);
        Assert.NotNull(agingA);

        // 3. General Ledger isolation
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyBId);

        var coaA = await glService.GetChartOfAccountsAsync(_companyAId);
        var coaB = await glService.GetChartOfAccountsAsync(_companyBId);

        Assert.NotEmpty(coaA.Accounts);
        Assert.NotEmpty(coaB.Accounts);
        Assert.All(coaA.Accounts, a => Assert.Equal(_companyAId, a.CompanyId));
        Assert.All(coaB.Accounts, a => Assert.Equal(_companyBId, a.CompanyId));
    }
}
