using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class SupplierPayableTests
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

    public SupplierPayableTests()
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
            GSTIN = "33EXLPS0720R2ZV",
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
            GSTIN = "33EXLPS0720R1ZW",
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

        var operatorUser = new AdityaPos.Core.Entities.Identity.User
        {
            Id = _operatorId,
            TenantId = _tenantId,
            Username = "ap_operator",
            Email = "accounts@tharunpaints.com",
            FullName = "Accounts Payable Operator"
        };
        context.Users.Add(operatorUser);

        context.SaveChanges();
        return context;
    }

    private async Task<Supplier> CreateSupplierAsync(AppDbContext context, string name, string gstin = "33AABCA1234D1Z5", decimal creditLimit = 500000m, int creditDays = 30)
    {
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = $"SUP-{Guid.NewGuid():N}"[..8].ToUpper(),
            Name = name,
            GSTIN = gstin,
            Phone = "9876543210",
            CreditPeriodDays = creditDays,
            CreditLimit = creditLimit,
            OutstandingBalance = 0.00m,
            IsActive = true
        };

        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();
        return supplier;
    }

    // 1. Supplier invoice creates AP ledger credit and increases supplier outstanding
    [Fact]
    public async Task SupplierInvoice_CreatesApLedgerCredit_AndIncreasesOutstanding()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Asian Paints Ltd", "33AAACA4992R1ZE");

        var request = new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-IN-2026-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 40000m,
            TaxAmount = 7200m,
            OtherCharges = 800m,
            GrandTotal = 48000m,
            Notes = "Bulk exterior emulsion stock"
        };

        var invoice = await apService.PostSupplierInvoiceAsync(request, _operatorId);

        Assert.NotNull(invoice);
        Assert.Equal(SupplierInvoiceStatus.Posted, invoice.Status);
        Assert.Equal(48000m, invoice.GrandTotal);
        Assert.Equal(0.00m, invoice.PaidAmount);
        Assert.Equal(48000m, invoice.BalanceDue);
        Assert.StartsWith("AP-INV-", invoice.InternalInvoiceNumber);

        // Verify supplier outstanding balance increased
        var updatedSupplier = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(48000m, updatedSupplier!.OutstandingBalance);

        // Verify AP ledger credit entry
        var ledgerEntry = await context.SupplierPayableLedgers
            .FirstOrDefaultAsync(l => l.SupplierInvoiceId == invoice.Id);

        Assert.NotNull(ledgerEntry);
        Assert.Equal(PayableEntryType.InvoiceCredit, ledgerEntry.EntryType);
        Assert.Equal(0.00m, ledgerEntry.DebitAmount);
        Assert.Equal(48000m, ledgerEntry.CreditAmount);
        Assert.Equal(48000m, ledgerEntry.RunningBalance);
        Assert.Equal(_companyAId, ledgerEntry.CompanyId);
        Assert.Equal(_branchA1Id, ledgerEntry.BranchId);
    }

    // 2. Duplicate supplier invoice number under same company is rejected
    [Fact]
    public async Task DuplicateSupplierInvoice_IsRejected()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Berger Paints India Ltd");

        var request = new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "BP-2026-9999",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 35000m
        };

        await apService.PostSupplierInvoiceAsync(request, _operatorId);

        // Attempt duplicate invoice
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            apService.PostSupplierInvoiceAsync(request, _operatorId));

        Assert.Contains("already been posted", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 3. Supplier invoice posting from receipt is idempotent
    [Fact]
    public async Task SupplierInvoicePosting_IsIdempotent()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Pidilite Industries Ltd");

        var receiptId = Guid.NewGuid();
        var receipt = new PurchaseReceipt
        {
            Id = receiptId,
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            ReceiptNumber = "PR-202611-0001",
            ReceiptDate = DateTime.UtcNow,
            Status = PurchaseReceiptStatus.Received,
            TotalAmount = 25000m
        };
        context.PurchaseReceipts.Add(receipt);
        await context.SaveChangesAsync();

        var invoice1 = await apService.PostSupplierInvoiceFromReceiptAsync(receiptId, "PIDI-BILL-101", userId: _operatorId);
        var invoice2 = await apService.PostSupplierInvoiceFromReceiptAsync(receiptId, "PIDI-BILL-101", userId: _operatorId);

        Assert.Equal(invoice1.Id, invoice2.Id);
        Assert.Equal(25000m, invoice1.GrandTotal);

        // Ledger entries should have exactly one credit entry
        var ledgerEntries = await context.SupplierPayableLedgers
            .Where(l => l.SupplierInvoiceId == invoice1.Id)
            .ToListAsync();

        Assert.Single(ledgerEntries);
        var updatedSupplier = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(25000m, updatedSupplier!.OutstandingBalance);
    }

    // 4. Full payment settles invoice
    [Fact]
    public async Task FullPayment_SettlesInvoice()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Fosroc Chemicals India");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "FOS-INV-500",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 50000m
        }, _operatorId);

        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 50000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            ReferenceNumber = "NEFT-12345678",
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = invoice.Id, Amount = 50000m }
            }
        }, _operatorId);

        Assert.Equal(50000m, payment.Amount);
        Assert.Equal(50000m, payment.AllocatedAmount);
        Assert.Equal(0.00m, payment.UnallocatedAmount);
        Assert.Single(payment.Allocations);

        var settledInvoice = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(SupplierInvoiceStatus.Paid, settledInvoice!.Status);
        Assert.Equal(50000m, settledInvoice.PaidAmount);
        Assert.Equal(0.00m, settledInvoice.BalanceDue);

        var updatedSupplier = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(0.00m, updatedSupplier!.OutstandingBalance);

        // Check running balance in AP ledger is 0
        var lastLedger = await context.SupplierPayableLedgers
            .Where(l => l.SupplierId == supplier.Id && l.CompanyId == _companyBId)
            .OrderByDescending(l => l.EntryDate).ThenByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync();

        Assert.NotNull(lastLedger);
        Assert.Equal(0.00m, lastLedger.RunningBalance);
        Assert.Equal(PayableEntryType.PaymentDebit, lastLedger.EntryType);
    }

    // 5. Partial payment reduces balance correctly
    [Fact]
    public async Task PartialPayment_ReducesBalanceCorrectly()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Sika India Pvt Ltd");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "SIKA-BILL-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 75000m
        }, _operatorId);

        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 30000m,
            PaymentMethod = SupplierPaymentMethod.Cheque,
            ReferenceNumber = "CHQ-004455",
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = invoice.Id, Amount = 30000m }
            }
        }, _operatorId);

        var updatedInvoice = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, updatedInvoice!.Status);
        Assert.Equal(30000m, updatedInvoice.PaidAmount);
        Assert.Equal(45000m, updatedInvoice.BalanceDue);

        var updatedSupplier = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(45000m, updatedSupplier!.OutstandingBalance);

        var ledger = await context.SupplierPayableLedgers
            .FirstOrDefaultAsync(l => l.SupplierPaymentId == payment.Id);
        Assert.NotNull(ledger);
        Assert.Equal(45000m, ledger.RunningBalance);
    }

    // 6. Payment allocated across multiple invoices
    [Fact]
    public async Task Payment_AllocatedAcrossMultipleInvoices()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "MYK Arment Private Ltd");

        var inv1 = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "MYK-101",
            InvoiceDate = DateTime.UtcNow.AddDays(-10),
            GrandTotal = 30000m
        }, _operatorId);

        var inv2 = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "MYK-102",
            InvoiceDate = DateTime.UtcNow.AddDays(-5),
            GrandTotal = 20000m
        }, _operatorId);

        // Payment of 45,000 allocated: 30,000 to inv1, 15,000 to inv2
        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 45000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = inv1.Id, Amount = 30000m },
                new() { SupplierInvoiceId = inv2.Id, Amount = 15000m }
            }
        }, _operatorId);

        Assert.Equal(45000m, payment.AllocatedAmount);
        Assert.Equal(0.00m, payment.UnallocatedAmount);
        Assert.Equal(2, payment.Allocations.Count);

        var updatedInv1 = await context.SupplierInvoices.FindAsync(inv1.Id);
        Assert.Equal(SupplierInvoiceStatus.Paid, updatedInv1!.Status);
        Assert.Equal(0.00m, updatedInv1.BalanceDue);

        var updatedInv2 = await context.SupplierInvoices.FindAsync(inv2.Id);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, updatedInv2!.Status);
        Assert.Equal(5000m, updatedInv2.BalanceDue);

        var updatedSupplier = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(5000m, updatedSupplier!.OutstandingBalance);
    }

    // 7. FIFO auto-allocation uses oldest invoices first
    [Fact]
    public async Task FIFOAllocation_UsesOldestInvoicesFirst()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Asian Paints Ltd");

        var olderInv = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-OLD-01",
            InvoiceDate = DateTime.UtcNow.AddDays(-20),
            GrandTotal = 25000m
        }, _operatorId);

        var newerInv = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-NEW-02",
            InvoiceDate = DateTime.UtcNow.AddDays(-5),
            GrandTotal = 35000m
        }, _operatorId);

        // Pay 30,000 using FIFO
        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 30000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = true
        }, _operatorId);

        Assert.Equal(30000m, payment.AllocatedAmount);
        Assert.Equal(0.00m, payment.UnallocatedAmount);
        Assert.Equal(2, payment.Allocations.Count);

        // Older invoice should be 100% paid
        var updatedOlder = await context.SupplierInvoices.FindAsync(olderInv.Id);
        Assert.Equal(SupplierInvoiceStatus.Paid, updatedOlder!.Status);
        Assert.Equal(0.00m, updatedOlder.BalanceDue);
        Assert.Equal(25000m, updatedOlder.PaidAmount);

        // Newer invoice should have 5,000 paid and 30,000 balance due
        var updatedNewer = await context.SupplierInvoices.FindAsync(newerInv.Id);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, updatedNewer!.Status);
        Assert.Equal(5000m, updatedNewer.PaidAmount);
        Assert.Equal(30000m, updatedNewer.BalanceDue);
    }

    // 8. Excess payment creates supplier advance
    [Fact]
    public async Task ExcessPayment_CreatesSupplierAdvance()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Nippon Paint India");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "NIPPON-101",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 20000m
        }, _operatorId);

        // Pay 35,000 (15,000 excess)
        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 35000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = true
        }, _operatorId);

        Assert.Equal(35000m, payment.Amount);
        Assert.Equal(20000m, payment.AllocatedAmount);
        Assert.Equal(15000m, payment.UnallocatedAmount); // Advance

        var updatedInvoice = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(SupplierInvoiceStatus.Paid, updatedInvoice!.Status);
        Assert.Equal(0.00m, updatedInvoice.BalanceDue);

        // Check summary reflects advance
        var summary = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyAId);
        Assert.Equal(15000m, summary.TotalAdvance);
        Assert.Equal(0.00m, summary.TotalPayable);
    }

    // 9. Advance can be allocated to later invoice
    [Fact]
    public async Task Advance_CanBeAllocatedToLaterInvoice()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Bostik India");

        // Record upfront unallocated advance of 20,000
        var advancePayment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 20000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Notes = "Raw materials booking advance"
        }, _operatorId);

        Assert.Equal(20000m, advancePayment.UnallocatedAmount);

        // New invoice arrives for 25,000
        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "BOSTIK-888",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 25000m
        }, _operatorId);

        // Allocate 15,000 from the advance payment to this invoice
        var allocDto = await apService.AllocateAdvanceAsync(new AllocateSupplierAdvanceRequest
        {
            SupplierPaymentId = advancePayment.Id,
            SupplierInvoiceId = invoice.Id,
            Amount = 15000m
        }, _operatorId);

        Assert.NotNull(allocDto);
        Assert.Equal(15000m, allocDto.AllocatedAmount);

        // Advance payment now has 5,000 unallocated
        var paymentCheck = await apService.GetPaymentByIdAsync(advancePayment.Id);
        Assert.Equal(15000m, paymentCheck.AllocatedAmount);
        Assert.Equal(5000m, paymentCheck.UnallocatedAmount);

        // Invoice balance is now 10,000
        var invoiceCheck = await apService.GetInvoiceByIdAsync(invoice.Id);
        Assert.Equal(10000m, invoiceCheck.BalanceDue);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, invoiceCheck.Status);
    }

    // 10. Allocation cannot exceed invoice balance
    [Fact]
    public async Task Allocation_CannotExceedInvoiceBalance()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Havells India");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "HVL-001",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 10000m
        }, _operatorId);

        // Attempt to allocate 12,000 to a 10,000 invoice
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
            {
                CompanyId = _companyAId,
                BranchId = _branchA1Id,
                SupplierId = supplier.Id,
                Amount = 12000m,
                PaymentMethod = SupplierPaymentMethod.BankTransfer,
                Allocations = new List<SupplierInvoiceAllocationRequest>
                {
                    new() { SupplierInvoiceId = invoice.Id, Amount = 12000m }
                }
            }, _operatorId));

        Assert.Contains("exceeds invoice balance", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 11. Cross-company payment allocation is strictly rejected
    [Fact]
    public async Task CrossCompanyPaymentAllocation_IsRejected()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Common Supplier Chemicals");

        // Invoice under Company A (T.S. Tharun Paints)
        var invoiceCompA = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "BILL-COMP-A",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 40000m
        }, _operatorId);

        // Attempt payment voucher under Company B (UniTech) allocating to Company A invoice
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
            {
                CompanyId = _companyBId,
                BranchId = _branchB1Id,
                SupplierId = supplier.Id,
                Amount = 40000m,
                PaymentMethod = SupplierPaymentMethod.BankTransfer,
                Allocations = new List<SupplierInvoiceAllocationRequest>
                {
                    new() { SupplierInvoiceId = invoiceCompA.Id, Amount = 40000m }
                }
            }, _operatorId));

        Assert.Contains("Cross-company payment allocation is forbidden", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 12. Supplier payment reversal restores invoice balances and posts ledger credit
    [Fact]
    public async Task SupplierPaymentReversal_RestoresInvoiceBalances()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Somany Tiles Ltd");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "SOM-777",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 50000m
        }, _operatorId);

        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 30000m,
            PaymentMethod = SupplierPaymentMethod.Cheque,
            ReferenceNumber = "CHQ-889900",
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = invoice.Id, Amount = 30000m }
            }
        }, _operatorId);

        // Check intermediate state
        var invMid = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(20000m, invMid!.BalanceDue);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, invMid.Status);

        // Reverse payment voucher
        var reversedPayment = await apService.ReversePaymentAsync(payment.Id, new ReverseSupplierPaymentRequest
        {
            Reason = "Cheque returned due to signature discrepancy"
        }, _operatorId);

        Assert.Equal(SupplierPaymentStatus.Reversed, reversedPayment.Status);
        Assert.NotNull(reversedPayment.ReversedAt);
        Assert.Equal("Cheque returned due to signature discrepancy", reversedPayment.ReversalReason);

        // Invoice balance restored to 50,000 and status back to Posted
        var invRestored = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(50000m, invRestored!.BalanceDue);
        Assert.Equal(0.00m, invRestored.PaidAmount);
        Assert.Equal(SupplierInvoiceStatus.Posted, invRestored.Status);

        // Supplier balance restored
        var supRestored = await context.Suppliers.FindAsync(supplier.Id);
        Assert.Equal(50000m, supRestored!.OutstandingBalance);

        // Ledger has PaymentReversalCredit entry
        var reversalLedger = await context.SupplierPayableLedgers
            .FirstOrDefaultAsync(l => l.SupplierPaymentId == payment.Id && l.EntryType == PayableEntryType.PaymentReversalCredit);

        Assert.NotNull(reversalLedger);
        Assert.Equal(30000m, reversalLedger.CreditAmount);
        Assert.Equal(50000m, reversalLedger.RunningBalance);
    }

    // 13. Payment reversal restores advance balance correctly and prevents subsequent advance allocation
    [Fact]
    public async Task PaymentReversal_RestoresAdvanceBalanceCorrectly()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Polyhose India");

        // Advance payment of 40,000 with 0 invoices
        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 40000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Notes = "Hose fitting advance"
        }, _operatorId);

        Assert.Equal(40000m, payment.UnallocatedAmount);

        // Check summary has 40,000 advance
        var summaryBefore = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyBId);
        Assert.Equal(40000m, summaryBefore.TotalAdvance);

        // Reverse advance payment
        await apService.ReversePaymentAsync(payment.Id, new ReverseSupplierPaymentRequest
        {
            Reason = "Advance cancelled by supplier request"
        }, _operatorId);

        // Summary should now show 0 advance
        var summaryAfter = await apService.GetSupplierApSummaryByIdAsync(supplier.Id, _companyBId);
        Assert.Equal(0.00m, summaryAfter.TotalAdvance);

        // Attempting to allocate from reversed payment should throw
        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "POLY-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 20000m
        }, _operatorId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            apService.AllocateAdvanceAsync(new AllocateSupplierAdvanceRequest
            {
                SupplierPaymentId = payment.Id,
                SupplierInvoiceId = invoice.Id,
                Amount = 10000m
            }, _operatorId));

        Assert.Contains("Cannot allocate from a reversed payment voucher", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 14. Double reversal of payment is rejected
    [Fact]
    public async Task DoubleReversal_IsRejected()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Asian Paints Ltd");

        var payment = await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 15000m,
            PaymentMethod = SupplierPaymentMethod.Cash
        }, _operatorId);

        await apService.ReversePaymentAsync(payment.Id, new ReverseSupplierPaymentRequest { Reason = "Mistake" }, _operatorId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            apService.ReversePaymentAsync(payment.Id, new ReverseSupplierPaymentRequest { Reason = "Mistake again" }, _operatorId));

        Assert.Contains("already been reversed", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // 15. Purchase return reduces AP exactly once (idempotent)
    [Fact]
    public async Task PurchaseReturn_ReducesApExactlyOnce()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Fosroc Chemicals");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "FOS-RET-INV",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 60000m
        }, _operatorId);

        var returnDoc = new SupplierReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceId = invoice.Id,
            ReturnNumber = "SR-202611-0001",
            ReturnDate = DateTime.UtcNow,
            Status = SupplierReturnStatus.Dispatched,
            Reason = "Damaged sealant cartridges",
            TotalAmount = 12000m
        };
        context.SupplierReturns.Add(returnDoc);
        await context.SaveChangesAsync();

        // Post purchase return credit note to AP
        var ledger1 = await apService.PostPurchaseReturnCreditNoteAsync(returnDoc.Id, _operatorId);
        Assert.NotNull(ledger1);
        Assert.Equal(PayableEntryType.ReturnDebit, ledger1.EntryType);
        Assert.Equal(12000m, ledger1.DebitAmount);
        Assert.Equal(48000m, ledger1.RunningBalance);

        // Verify invoice balance reduced
        var updatedInvoice = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(48000m, updatedInvoice!.BalanceDue);
        Assert.Equal(SupplierInvoiceStatus.PartiallyPaid, updatedInvoice.Status);

        // Idempotent retry: should return same ledger entry and not reduce invoice again
        var ledger2 = await apService.PostPurchaseReturnCreditNoteAsync(returnDoc.Id, _operatorId);
        Assert.Equal(ledger1.Id, ledger2!.Id);

        var checkInvoiceAgain = await context.SupplierInvoices.FindAsync(invoice.Id);
        Assert.Equal(48000m, checkInvoiceAgain!.BalanceDue); // Still 48,000, not 36,000
    }

    // 16. Return against fully paid invoice creates correct supplier credit in ledger
    [Fact]
    public async Task ReturnAgainstFullyPaidInvoice_CreatesCorrectSupplierCredit()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Bostik India");

        var invoice = await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "BST-PAID-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 10000m
        }, _operatorId);

        // Fully pay
        await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            Amount = 10000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Allocations = new List<SupplierInvoiceAllocationRequest>
            {
                new() { SupplierInvoiceId = invoice.Id, Amount = 10000m }
            }
        }, _operatorId);

        // Process a return of 3000 against this paid invoice
        var returnDoc = new SupplierReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceId = invoice.Id,
            ReturnNumber = "SR-PAID-RET-01",
            ReturnDate = DateTime.UtcNow,
            Status = SupplierReturnStatus.Dispatched,
            Reason = "Defective packaging returned after full payment",
            TotalAmount = 3000m
        };
        context.SupplierReturns.Add(returnDoc);
        await context.SaveChangesAsync();

        var ledger = await apService.PostPurchaseReturnCreditNoteAsync(returnDoc.Id, _operatorId);

        Assert.NotNull(ledger);
        Assert.Equal(PayableEntryType.ReturnDebit, ledger.EntryType);
        Assert.Equal(3000m, ledger.DebitAmount);
        Assert.Equal(-3000m, ledger.RunningBalance); // Negative running balance represents supplier owing us money (credit note balance)
    }

    // 17. Supplier statement opening and closing balances reconcile
    [Fact]
    public async Task SupplierStatement_OpeningAndClosingBalancesReconcile()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Asian Paints Sankarankovil");

        var baseDate = DateTime.UtcNow.Date.AddDays(-60);

        // 1. Prior invoice: 50,000 (45 days ago)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-OLD-MTH",
            InvoiceDate = baseDate.AddDays(15), // -45 days
            GrandTotal = 50000m
        }, _operatorId);

        // 2. Prior partial payment: 20,000 (40 days ago)
        await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 20000m,
            PaymentDate = baseDate.AddDays(20), // -40 days
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = true
        }, _operatorId);

        // Opening balance at -30 days should be 30,000
        var fromDate = baseDate.AddDays(30); // -30 days
        var toDate = DateTime.UtcNow.Date.AddDays(1);

        // Current period invoice: 25,000 (15 days ago)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-CURR-01",
            InvoiceDate = baseDate.AddDays(45), // -15 days
            GrandTotal = 25000m
        }, _operatorId);

        // Current period payment: 15,000 (5 days ago)
        await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 15000m,
            PaymentDate = baseDate.AddDays(55), // -5 days
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = true
        }, _operatorId);

        var statement = await apService.GetSupplierStatementAsync(new SupplierStatementRequest
        {
            SupplierId = supplier.Id,
            CompanyId = _companyAId,
            FromDate = fromDate,
            ToDate = toDate
        });

        Assert.NotNull(statement);
        Assert.Equal(30000m, statement.OpeningBalance);
        Assert.Equal(25000m, statement.TotalCredits);
        Assert.Equal(15000m, statement.TotalDebits);
        Assert.Equal(40000m, statement.ClosingBalance); // 30,000 + 25,000 - 15,000 = 40,000

        Assert.Equal(statement.OpeningBalance + statement.TotalCredits - statement.TotalDebits, statement.ClosingBalance);
        Assert.Equal("T.S. Tharun Paints", statement.SellerCompanyName);
        Assert.Equal("33EXLPS0720R2ZV", statement.SellerGSTIN);
        Assert.Equal(2, statement.Lines.Count);
    }

    // 18. Aging report uses correct due date boundaries
    [Fact]
    public async Task AgingReport_UsesCorrectDueDateBoundaries()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "UniTech Master Chemicals");

        var today = DateTime.UtcNow.Date;

        // 1. Current / Not Due: Due in 10 days (10,000)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AGE-CURR",
            InvoiceDate = today.AddDays(-10),
            DueDate = today.AddDays(10),
            GrandTotal = 10000m
        }, _operatorId);

        // 2. 1-30 days overdue: Due 15 days ago (15,000)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AGE-1-30",
            InvoiceDate = today.AddDays(-45),
            DueDate = today.AddDays(-15),
            GrandTotal = 15000m
        }, _operatorId);

        // 3. 31-60 days overdue: Due 45 days ago (20,000)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AGE-31-60",
            InvoiceDate = today.AddDays(-75),
            DueDate = today.AddDays(-45),
            GrandTotal = 20000m
        }, _operatorId);

        // 4. 61-90 days overdue: Due 75 days ago (25,000)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AGE-61-90",
            InvoiceDate = today.AddDays(-105),
            DueDate = today.AddDays(-75),
            GrandTotal = 25000m
        }, _operatorId);

        // 5. 90+ days overdue: Due 120 days ago (30,000)
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AGE-90-PLUS",
            InvoiceDate = today.AddDays(-150),
            DueDate = today.AddDays(-120),
            GrandTotal = 30000m
        }, _operatorId);

        var report = await apService.GetAgingReportAsync(_companyBId, asOfDate: today);

        Assert.NotNull(report);
        Assert.Equal(100000m, report.TotalPayable);
        Assert.Equal(10000m, report.CurrentNotDue);
        Assert.Equal(15000m, report.Days1To30);
        Assert.Equal(20000m, report.Days31To60);
        Assert.Equal(25000m, report.Days61To90);
        Assert.Equal(30000m, report.Days90Plus);

        var supRow = Assert.Single(report.SupplierBreakdown);
        Assert.Equal(supplier.Id, supRow.SupplierId);
        Assert.Equal(100000m, supRow.TotalPayable);
        Assert.Equal(10000m, supRow.CurrentNotDue);
        Assert.Equal(15000m, supRow.Days1To30);
        Assert.Equal(20000m, supRow.Days31To60);
        Assert.Equal(25000m, supRow.Days61To90);
        Assert.Equal(30000m, supRow.Days90Plus);
    }

    // 19. Company-wise AP totals and balances are completely isolated
    [Fact]
    public async Task CompanyWiseApTotals_AreIsolated()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier = await CreateSupplierAsync(context, "Common Manufacturer Corp");

        // Bill under Company A (T.S. Tharun Paints): 60,000
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "COMP-A-BILL-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 60000m
        }, _operatorId);

        // Bill under Company B (UniTech): 40,000
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "COMP-B-BILL-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 40000m
        }, _operatorId);

        // Pay 20,000 under Company A
        await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Amount = 20000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = true
        }, _operatorId);

        // Supplier summary across all companies
        var summaryAll = await apService.GetSupplierApSummaryByIdAsync(supplier.Id);
        var compABalance = summaryAll.CompanyBalances.First(c => c.CompanyId == _companyAId);
        Assert.Equal(40000m, compABalance.TotalPayable);

        // Company B balance should still be untouched at 40,000
        var compBBalance = summaryAll.CompanyBalances.First(c => c.CompanyId == _companyBId);
        Assert.Equal(40000m, compBBalance.TotalPayable);

        // Check aging report isolation
        var agingA = await apService.GetAgingReportAsync(_companyAId);
        Assert.Equal(40000m, agingA.TotalPayable);

        var agingB = await apService.GetAgingReportAsync(_companyBId);
        Assert.Equal(40000m, agingB.TotalPayable);
    }

    // 20. AP Dashboard aggregates totals and multi-company cards
    [Fact]
    public async Task APDashboard_AggregatesTotalsAndCompanySummaries()
    {
        using var context = CreateDbContext();
        var apService = new SupplierPayableService(context, _tenantService);
        var supplier1 = await CreateSupplierAsync(context, "Berger Paints");
        var supplier2 = await CreateSupplierAsync(context, "Fosroc Chemicals");

        // Bill 1: Company A, 30,000
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier1.Id,
            SupplierInvoiceNumber = "DASH-A-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 30000m
        }, _operatorId);

        // Bill 2: Company B, 50,000
        await apService.PostSupplierInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier2.Id,
            SupplierInvoiceNumber = "DASH-B-01",
            InvoiceDate = DateTime.UtcNow,
            GrandTotal = 50000m
        }, _operatorId);

        // Advance payment: Company B, 10,000 advance
        await apService.RecordPaymentVoucherAsync(new RecordSupplierPaymentVoucherRequest
        {
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            SupplierId = supplier2.Id,
            Amount = 10000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            AutoAllocateFIFO = false,
            Notes = "Dashboard unallocated advance"
        }, _operatorId);

        var dashboard = await apService.GetApDashboardAsync();

        Assert.NotNull(dashboard);
        Assert.Equal(80000m, dashboard.TotalPayable);
        Assert.Equal(10000m, dashboard.TotalAdvances);
        Assert.NotNull(dashboard.TharunPaintsSummary);
        Assert.NotNull(dashboard.UniTechSummary);

        Assert.Equal(30000m, dashboard.TharunPaintsSummary!.TotalPayable);
        Assert.Equal(50000m, dashboard.UniTechSummary!.TotalPayable);
        Assert.Equal(10000m, dashboard.UniTechSummary!.TotalAdvance);
    }
}
