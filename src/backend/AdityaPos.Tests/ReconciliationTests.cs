using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Reconciliation;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class ReconciliationTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints (GSTIN: 33EXLPS0720R1ZW)
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals (GSTIN: 33EXLPS0720R2ZV)
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchA2Id = Guid.NewGuid(); // TSTP-VLG
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _branchB2Id = Guid.NewGuid(); // UT-TNV
    private readonly Guid _branchB3Id = Guid.NewGuid(); // UT-SKL
    private readonly Guid _operatorId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public ReconciliationTests()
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
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            Phone = "9750507565"
        };

        var companyB = new Company
        {
            Id = _companyBId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech",
            GSTIN = "33EXLPS0720R2ZV",
            AddressLine1 = "Plot No. 84, 2/617, Maahin Manzil",
            City = "Madurai",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "625020",
            Phone = "9487857565"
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

        var branchB2 = new Branch
        {
            Id = _branchB2Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            Name = "UniTech – Tirunelveli",
            BranchCode = "UT-TNV",
            InvoicePrefix = "UT/TNV",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchB3 = new Branch
        {
            Id = _branchB3Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            Name = "UniTech – Sankarankovil",
            BranchCode = "UT-SKL",
            InvoicePrefix = "UT/SKL",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchA2, branchB1, branchB2, branchB3);

        var operatorUser = new User
        {
            Id = _operatorId,
            TenantId = _tenantId,
            Username = "reconciliation_auditor",
            Email = "audit@tharunpaints.com",
            FullName = "Internal Financial Auditor"
        };
        context.Users.Add(operatorUser);

        context.SaveChanges();
        return context;
    }

    private async Task<ProductVariant> CreateVariantAsync(AppDbContext context, string name, string sku = "SKU-001")
    {
        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints & Primers" };
        var brand = new Brand { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Asian Paints" };
        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = name,
            CategoryId = category.Id,
            BrandId = brand.Id,
            IsActive = true
        };
        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = name,
            SKU = sku,
            PurchasePrice = 3000m,
            SellingPrice = 4000m,
            IsActive = true
        };

        context.Categories.Add(category);
        context.Brands.Add(brand);
        context.Products.Add(product);
        context.ProductVariants.Add(variant);
        await context.SaveChangesAsync();
        return variant;
    }

    private async Task<Customer> CreateCustomerAsync(AppDbContext context, string name)
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = name,
            Phone = "9876543210",
            OutstandingBalance = 0m,
            IsActive = true
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        return customer;
    }

    private async Task<Supplier> CreateSupplierAsync(AppDbContext context, string name, string gstin = "33AAACA4992R1ZE")
    {
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = $"SUP-{Guid.NewGuid():N}"[..8].ToUpper(),
            Name = name,
            GSTIN = gstin,
            Phone = "9876543210",
            OutstandingBalance = 0m,
            IsActive = true
        };
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();
        return supplier;
    }

    // 1. AR Invoice Balance matches AR Ledger (GrandTotal - PaidAmount == BalanceDue)
    [Fact]
    public async Task ArInvoiceBalance_MatchesArLedger_ReconcilesPassed()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "M. Karthik Builders");

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/SKL/2026/0001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 10000m,
            TotalTaxAmount = 1800m,
            GrandTotal = 11800m,
            PaidAmount = 5000m,
            BalanceDue = 6800m,
            Status = SaleStatus.Completed
        };

        // Add matching checkout payment
        sale.Payments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            Amount = 5000m,
            PaymentMethod = PaymentMethodType.UPI,
            CreatedAt = DateTime.UtcNow
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        Assert.NotNull(run);
        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
        Assert.True(run.PassedChecks >= 1);
    }

    // 2. AP Invoice Balance matches AP Ledger (GrandTotal - PaidAmount == BalanceDue)
    [Fact]
    public async Task ApInvoiceBalance_MatchesApLedger_ReconcilesPassed()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Berger Paints India Ltd");

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "INV-BP-2026-091",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 20000m,
            TaxAmount = 3600m,
            GrandTotal = 23600m,
            PaidAmount = 10000m,
            BalanceDue = 13600m,
            Status = SupplierInvoiceStatus.PartiallyPaid
        };

        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        Assert.NotNull(run);
        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
        Assert.True(run.PassedChecks >= 1);
    }

    // 3. AR Payment Allocations reconcile with receipt totals
    [Fact]
    public async Task ArPaymentAllocations_ReconcileWithReceiptTotals()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Lakshmi Constructions");

        var payment = new CustomerPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PaymentNumber = "REC-TSTP-2026-0001",
            PaymentDate = DateTime.UtcNow,
            Amount = 15000m,
            AllocatedAmount = 10000m,
            UnallocatedAmount = 5000m,
            Status = CustomerPaymentStatus.Active
        };

        var saleId = Guid.NewGuid();
        payment.Allocations.Add(new PaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CustomerPaymentId = payment.Id,
            SaleId = saleId,
            AllocatedAmount = 10000m,
            AllocationDate = DateTime.UtcNow,
            IsReversed = false
        });

        context.CustomerPayments.Add(payment);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
    }

    // 4. AP Payment Allocations reconcile with payment voucher totals
    [Fact]
    public async Task ApPaymentAllocations_ReconcileWithPaymentVoucherTotals()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Pidilite Industries");

        var payment = new SupplierPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            PaymentNumber = "PAY-UT-2026-0001",
            PaymentDate = DateTime.UtcNow,
            Amount = 25000m,
            AllocatedAmount = 25000m,
            UnallocatedAmount = 0m,
            Status = SupplierPaymentStatus.Active
        };

        var invId = Guid.NewGuid();
        payment.Allocations.Add(new SupplierPaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SupplierPaymentId = payment.Id,
            SupplierInvoiceId = invId,
            AllocatedAmount = 25000m,
            AllocationDate = DateTime.UtcNow,
            IsReversed = false
        });

        context.SupplierPayments.Add(payment);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyBId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
    }

    // 5. Customer Advance Balance Reconciles
    [Fact]
    public async Task CustomerAdvanceBalance_Reconciles()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Ganesh Builders");

        // Customer pays Rs 20,000 pure advance (Allocated = 0, Unallocated = 20,000)
        var payment = new CustomerPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PaymentNumber = "REC-ADV-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 20000m,
            AllocatedAmount = 0m,
            UnallocatedAmount = 20000m,
            Status = CustomerPaymentStatus.Active
        };

        context.CustomerPayments.Add(payment);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
    }

    // 6. Supplier Advance Balance Reconciles
    [Fact]
    public async Task SupplierAdvanceBalance_Reconciles()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Sika India Pvt Ltd");

        // Supplier advance voucher of Rs 30,000
        var payment = new SupplierPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            PaymentNumber = "PAY-ADV-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 30000m,
            AllocatedAmount = 0m,
            UnallocatedAmount = 30000m,
            Status = SupplierPaymentStatus.Active
        };

        context.SupplierPayments.Add(payment);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyBId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
    }

    // 7. Branch Stock Balance matches Stock Transaction movement history
    [Fact]
    public async Task BranchStockBalance_MatchesStockTransactionHistory()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var variant = await CreateVariantAsync(context, "Apex Weatherproof Emulsion 20L", "APEX-20L");

        var stock = new BranchStock
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ProductVariantId = variant.Id,
            CurrentStock = 35m,
            ReorderPoint = 10m
        };
        context.BranchStocks.Add(stock);

        // Add matching transactions: In +50, Out -15 = 35
        context.StockTransactions.AddRange(
            new StockTransaction
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                BranchId = _branchA1Id,
                ProductVariantId = variant.Id,
                TransactionType = StockTransactionType.PurchaseReceipt,
                QuantityIn = 50m,
                QuantityOut = 0m,
                BalanceAfter = 50m,
                TransactionDate = DateTime.UtcNow.AddDays(-2)
            },
            new StockTransaction
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                BranchId = _branchA1Id,
                ProductVariantId = variant.Id,
                TransactionType = StockTransactionType.SaleGst,
                QuantityIn = 0m,
                QuantityOut = 15m,
                BalanceAfter = 35m,
                TransactionDate = DateTime.UtcNow.AddDays(-1)
            }
        );
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.Inventory
        }, _operatorId);

        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalInventoryDiscrepancy);
    }

    // 8. Purchase Receipt Quantities reconcile with inventory movements
    [Fact]
    public async Task PurchaseReceiptQuantities_ReconcileWithInventoryMovements()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var variant = await CreateVariantAsync(context, "SmartCare Damp Proof 20L", "DAMP-20L");

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            ReceiptNumber = "GRN-2026-0001",
            ReceiptDate = DateTime.UtcNow,
            Status = PurchaseReceiptStatus.Received
        };

        receipt.Items.Add(new PurchaseReceiptItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            PurchaseReceiptId = receipt.Id,
            ProductVariantId = variant.Id,
            ReceivedQuantity = 20m,
            UnitCost = 2500m
        });

        context.PurchaseReceipts.Add(receipt);

        // Add matching StockTransaction
        context.StockTransactions.Add(new StockTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            ProductVariantId = variant.Id,
            TransactionType = StockTransactionType.PurchaseReceipt,
            SourceDocumentType = "PurchaseReceipt",
            SourceDocumentId = receipt.Id,
            QuantityIn = 20m,
            QuantityOut = 0m,
            BalanceAfter = 20m,
            TransactionDate = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.Inventory
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalInventoryDiscrepancy);
    }

    // 9. Sales Quantities reconcile with inventory movements
    [Fact]
    public async Task SalesQuantities_ReconcileWithInventoryMovements()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var variant = await CreateVariantAsync(context, "Tractor Emulsion 20L", "TRAC-20L");
        var customer = await CreateCustomerAsync(context, "Selvam Painters");

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/SKL/2026/0002",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 6000m,
            TotalTaxAmount = 1080m,
            GrandTotal = 7080m,
            PaidAmount = 7080m,
            BalanceDue = 0m,
            Status = SaleStatus.Completed
        };

        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = variant.Id,
            Quantity = 3m,
            UnitPrice = 2000m,
            LineTotal = 6000m
        });

        context.Sales.Add(sale);

        // Matching StockTransaction
        context.StockTransactions.Add(new StockTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            ProductVariantId = variant.Id,
            TransactionType = StockTransactionType.SaleGst,
            SourceDocumentType = "Sale",
            SourceDocumentId = sale.Id,
            QuantityIn = 0m,
            QuantityOut = 3m,
            BalanceAfter = 7m,
            TransactionDate = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.Inventory
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalInventoryDiscrepancy);
    }

    // 10. Stock Transfer Source & Destination Quantities Reconcile
    [Fact]
    public async Task StockTransferSourceAndDestinationQuantities_Reconcile()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var variant = await CreateVariantAsync(context, "UniTech Waterproof Additive 50L", "UT-WA-50L");

        var transfer = new StockTransfer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            TransferNumber = "TRF-UT-2026-0001",
            SourceCompanyId = _companyBId,
            SourceBranchId = _branchB1Id,
            DestinationCompanyId = _companyBId,
            DestinationBranchId = _branchB2Id,
            Status = StockTransferStatus.Received,
            TransferType = TransferType.SameCompany,
            TransferDate = DateTime.UtcNow
        };

        transfer.Items.Add(new StockTransferItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            StockTransferId = transfer.Id,
            ProductVariantId = variant.Id,
            QuantityRequested = 25m,
            QuantityDispatched = 25m,
            QuantityReceived = 24m,
            QuantityDamaged = 1m,
            QuantityMissing = 0m,
            QuantityInTransit = 0m
        });

        context.StockTransfers.Add(transfer);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyBId,
            Scope = ReconciliationScope.StockTransfers
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalInventoryDiscrepancy);
    }

    // 11. Cross-Company Reconciliation is Blocked
    [Fact]
    public async Task CrossCompanyReconciliation_IsBlocked()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);

        // Company A with Branch B1 (UniTech Madurai) - cross-company mismatch
        var request = new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchB1Id,
            Scope = ReconciliationScope.All
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            recService.ExecuteReconciliationRunAsync(request, _operatorId));

        Assert.Contains("Cross-company reconciliation is blocked", ex.Message);
    }

    // 12. Unauthorized Branch Reconciliation is Blocked when branch is not found
    [Fact]
    public async Task UnauthorizedBranchReconciliation_IsBlocked_WhenBranchNotFound()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);

        var request = new StartReconciliationRequest
        {
            BranchId = Guid.NewGuid(), // Non-existent branch
            Scope = ReconciliationScope.All
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            recService.ExecuteReconciliationRunAsync(request, _operatorId));
    }

    // 13. Reconciliation detects deliberately introduced discrepancies
    [Fact]
    public async Task Reconciliation_DetectsDeliberatelyIntroducedDiscrepancies()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Defective Ledger Client");

        // Corrupted sale: GrandTotal 10,000, Paid 2,000, but BalanceDue is maliciously set to 5,000 instead of 8,000
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/CORRUPT/001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 10000m,
            TotalTaxAmount = 0m,
            GrandTotal = 10000m,
            PaidAmount = 2000m,
            BalanceDue = 5000m, // Discrepancy of 3000m
            Status = SaleStatus.Completed
        };

        sale.Payments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            Amount = 2000m,
            PaymentMethod = PaymentMethodType.Cash,
            CreatedAt = DateTime.UtcNow
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        Assert.True(run.FailedChecks >= 1);
        Assert.True(run.TotalFinancialDiscrepancy >= 3000m);

        var results = await recService.GetReconciliationResultsAsync(run.Id);
        var errorResult = results.FirstOrDefault(r => r.DocumentNumber == sale.InvoiceNumber && r.Status == ReconciliationStatus.DiscrepancyDetected);
        Assert.NotNull(errorResult);
        Assert.Equal(8000m, errorResult.ExpectedValue);
        Assert.Equal(5000m, errorResult.ActualValue);
        Assert.Equal(-3000m, errorResult.Discrepancy);
    }

    // 14. Reconciliation does not modify source financial records (Read-Only)
    [Fact]
    public async Task Reconciliation_DoesNotModifySourceFinancialRecords()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Audit Integrity Customer");

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/INTEGRITY/001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 5000m,
            TotalTaxAmount = 900m,
            GrandTotal = 5900m,
            PaidAmount = 2000m,
            BalanceDue = 3900m,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var origGrandTotal = sale.GrandTotal;
        var origPaidAmount = sale.PaidAmount;
        var origBalanceDue = sale.BalanceDue;

        // Run reconciliation
        await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.All
        }, _operatorId);

        // Reload sale from context to verify immutability
        var reloadedSale = await context.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sale.Id);
        Assert.NotNull(reloadedSale);
        Assert.Equal(origGrandTotal, reloadedSale.GrandTotal);
        Assert.Equal(origPaidAmount, reloadedSale.PaidAmount);
        Assert.Equal(origBalanceDue, reloadedSale.BalanceDue);
    }

    // 15. Repeated reconciliation runs produce consistent results
    [Fact]
    public async Task RepeatedReconciliationRuns_ProduceConsistentResults()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Consistent Runs Supplier");

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "INV-CONSISTENT-01",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 15000m,
            TaxAmount = 2700m,
            GrandTotal = 17700m,
            PaidAmount = 7700m,
            BalanceDue = 10000m,
            Status = SupplierInvoiceStatus.PartiallyPaid
        };
        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var run1 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyBId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        var run2 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyBId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        Assert.Equal(run1.TotalChecks, run2.TotalChecks);
        Assert.Equal(run1.PassedChecks, run2.PassedChecks);
        Assert.Equal(run1.FailedChecks, run2.FailedChecks);
        Assert.Equal(run1.TotalFinancialDiscrepancy, run2.TotalFinancialDiscrepancy);
    }

    // 16. Reconciliation History preserves previous results
    [Fact]
    public async Task ReconciliationHistory_PreservesPreviousResults()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);

        var run1 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        var run2 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        var allRuns = await recService.GetReconciliationRunsAsync();
        Assert.Equal(2, allRuns.Count);
        Assert.NotEqual(run1.Id, run2.Id);
        Assert.NotEqual(run1.RunNumber, run2.RunNumber);

        var fetchedRun1 = await recService.GetReconciliationRunByIdAsync(run1.Id);
        Assert.NotNull(fetchedRun1);
        Assert.Equal(run1.RunNumber, fetchedRun1.RunNumber);
    }

    // 17. Payment Reversal Discrepancies are detected
    [Fact]
    public async Task PaymentReversalDiscrepancies_AreDetected()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Reversal Discrepancy Customer");

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/REV/001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 10000m,
            TotalTaxAmount = 1800m,
            GrandTotal = 11800m,
            PaidAmount = 5000m, // Still recorded as 5000 paid
            BalanceDue = 6800m,
            Status = SaleStatus.Completed
        };

        // Allocation was reversed, but sale.PaidAmount was not adjusted!
        sale.PaymentAllocations.Add(new PaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            AllocatedAmount = 5000m,
            AllocationDate = DateTime.UtcNow,
            IsReversed = true // REVERSED!
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        // Expected paid = 0, actual paid = 5000 => Discrepancy
        Assert.True(run.FailedChecks >= 1);
        var results = await recService.GetReconciliationResultsAsync(run.Id);
        var discrepancy = results.FirstOrDefault(r => r.DocumentNumber.EndsWith("-PAID"));
        Assert.NotNull(discrepancy);
        Assert.Equal(0m, discrepancy.ExpectedValue);
        Assert.Equal(5000m, discrepancy.ActualValue);
    }

    // 18. Duplicate posting discrepancies are detected
    [Fact]
    public async Task DuplicatePostingDiscrepancies_AreDetected()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Duplicate Posting Supplier");

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "INV-DUP-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 10000m,
            TaxAmount = 0m,
            GrandTotal = 10000m,
            PaidAmount = 10000m,
            BalanceDue = 0m,
            Status = SupplierInvoiceStatus.Paid
        };

        // Two allocations of 10,000 each = 20,000 (duplicate posting against 10,000 invoice)
        invoice.PaymentAllocations.Add(new SupplierPaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SupplierInvoiceId = invoice.Id,
            AllocatedAmount = 10000m,
            IsReversed = false
        });
        invoice.PaymentAllocations.Add(new SupplierPaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SupplierInvoiceId = invoice.Id,
            AllocatedAmount = 10000m,
            IsReversed = false
        });

        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.SupplierAp
        }, _operatorId);

        Assert.True(run.FailedChecks >= 1);
        var results = await recService.GetReconciliationResultsAsync(run.Id);
        var dupResult = results.FirstOrDefault(r => r.DocumentNumber.EndsWith("-ALLOC"));
        Assert.NotNull(dupResult);
        Assert.Equal(20000m, dupResult.ActualValue);
        Assert.Equal(10000m, dupResult.ExpectedValue);
    }

    // 19. Decimal financial calculations reconcile correctly with paise precision
    [Fact]
    public async Task DecimalFinancialCalculations_ReconcileCorrectly()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Paise Precision Customer");

        // Precise decimal amounts: 1435.65 GrandTotal, 435.40 Paid, 1000.25 BalanceDue
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/PAISE/001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 1216.65m,
            TotalTaxAmount = 219.00m,
            GrandTotal = 1435.65m,
            PaidAmount = 435.40m,
            BalanceDue = 1000.25m,
            Status = SaleStatus.Completed
        };

        sale.Payments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            Amount = 435.40m,
            PaymentMethod = PaymentMethodType.Cash,
            CreatedAt = DateTime.UtcNow
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);
    }

    // 20. Run comparison and CSV export succeed
    [Fact]
    public async Task Reconciliation_CompareRunsAndExportCsv_Succeeds()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);
        var customer = await CreateCustomerAsync(context, "Comparison Test Customer");

        // Run 1: Clean data
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP/CMP/001",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 5000m,
            PaidAmount = 5000m,
            BalanceDue = 0m,
            Status = SaleStatus.Completed
        };
        sale.Payments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            Amount = 5000m,
            PaymentMethod = PaymentMethodType.Cash,
            CreatedAt = DateTime.UtcNow
        });
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var run1 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        // Intentionally modify to introduce discrepancy for Run 2
        sale.BalanceDue = 2000m; // Discrepancy!
        await context.SaveChangesAsync();

        var run2 = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            Scope = ReconciliationScope.CustomerAr
        }, _operatorId);

        // Compare run1 (baseline) with run2 (target)
        var comparison = await recService.CompareReconciliationRunsAsync(run1.Id, run2.Id);
        Assert.NotNull(comparison);
        Assert.True(comparison.NewDiscrepancies.Count >= 1 || comparison.ChangedDiscrepancies.Count >= 1);

        // Test CSV export
        var csvBytes = await recService.ExportReconciliationCsvAsync(run2.Id);
        Assert.NotNull(csvBytes);
        Assert.True(csvBytes.Length > 0);

        var csvContent = Encoding.UTF8.GetString(csvBytes);
        Assert.Contains("RunNumber,Category,Company,Branch,DocumentNumber", csvContent);
    }
}
