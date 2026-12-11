using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Identity;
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

public class GeneralLedgerTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints (33EXLPS0720R1ZW)
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals (33EXLPS0720R2ZV)
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _userId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public GeneralLedgerTests()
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
            BranchCode = "TSTP-SKL",
            Name = "Tharun Paints Sankarankovil Main",
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            Phone = "9750507565",
            IsActive = true
        };

        var branchB1 = new Branch
        {
            Id = _branchB1Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchCode = "UT-MDU",
            Name = "UniTech Madurai Central",
            AddressLine1 = "Plot No. 84, Maahin Manzil",
            City = "Madurai",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "625020",
            Phone = "9487857565",
            IsActive = true
        };

        var user = new User
        {
            Id = _userId,
            TenantId = _tenantId,
            Username = "admin@sermaraj.com",
            Email = "admin@sermaraj.com",
            FullName = "Admin User",
            IsActive = true
        };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchB1);
        context.Users.Add(user);
        context.SaveChanges();

        return context;
    }

    [Fact]
    public async Task EnsureDefaultChartOfAccounts_SeedsAllRequiredAccounts()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);

        var count = await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        Assert.True(count >= 20);

        var coaSummary = await glService.GetChartOfAccountsAsync(_companyAId);
        var accounts = coaSummary.Accounts;

        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.CashInHand);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.AccountsReceivable);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.AccountsPayable);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.SalesRevenue);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.Purchases);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.OutputCgst);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.OutputSgst);
        Assert.Contains(accounts, a => a.SystemRole == SystemAccountRole.OpeningBalanceEquity);
    }

    [Fact]
    public async Task BalancedJournal_PostsSuccessfully()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            JournalDate = DateTime.UtcNow,
            Description = "Counter Cash Sale Test",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 1500m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 1500m }
            }
        };

        var result = await glService.CreateDraftJournalEntryAsync(request, _userId);

        Assert.NotNull(result);
        Assert.Equal(JournalStatus.Posted, result.Status);
        Assert.Equal(1500m, result.TotalDebit);
        Assert.Equal(1500m, result.TotalCredit);
    }

    [Fact]
    public async Task UnbalancedJournal_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            JournalDate = DateTime.UtcNow,
            Description = "Unbalanced Journal Test",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 1500m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 1400m }
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.CreateDraftJournalEntryAsync(request, _userId));
    }

    [Fact]
    public async Task NegativeAmount_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Negative Line Test",
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = -500m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = -500m }
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.CreateDraftJournalEntryAsync(request, _userId));
    }

    [Fact]
    public async Task BothDebitAndCreditOnSameLine_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Both Debit & Credit Test",
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 100m, CreditAmount = 100m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 100m }
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.CreateDraftJournalEntryAsync(request, _userId));
    }

    [Fact]
    public async Task LessThanTwoLines_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Single Line Test",
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 500m, CreditAmount = 0m }
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.CreateDraftJournalEntryAsync(request, _userId));
    }

    [Fact]
    public async Task CrossCompanyAccount_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyBId);

        var cashAccCompanyA = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAccCompanyB = await glService.GetSystemAccountAsync(_companyBId, SystemAccountRole.SalesRevenue);

        var request = new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Cross Company Accounts Test",
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAccCompanyA.Id, DebitAmount = 1000m, CreditAmount = 0m },
                new() { AccountId = salesAccCompanyB.Id, DebitAmount = 0m, CreditAmount = 1000m } // Cross-company!
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.CreateDraftJournalEntryAsync(request, _userId));
    }

    [Fact]
    public async Task ReverseJournalEntry_CreatesExactOppositeEntry()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var entry = await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            JournalDate = DateTime.UtcNow,
            Description = "Original sale entry",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 2000m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 2000m }
            }
        }, _userId);

        var reversal = await glService.ReverseJournalEntryAsync(entry.Id, "Customer billing cancellation", _userId);

        Assert.NotNull(reversal);
        Assert.Equal(JournalStatus.Posted, reversal.Status);
        Assert.Equal(2000m, reversal.TotalDebit);
        Assert.Equal(2000m, reversal.TotalCredit);
        Assert.Equal(entry.Id, reversal.ReversalOfJournalEntryId);

        // Check inverted lines
        var revCashLine = reversal.Lines.First(l => l.AccountId == cashAcc.Id);
        Assert.Equal(0m, revCashLine.DebitAmount);
        Assert.Equal(2000m, revCashLine.CreditAmount); // Inverted!

        var revSalesLine = reversal.Lines.First(l => l.AccountId == salesAcc.Id);
        Assert.Equal(2000m, revSalesLine.DebitAmount); // Inverted!
        Assert.Equal(0m, revSalesLine.CreditAmount);

        // Original entry should now be marked Reversed
        var updatedOriginal = await glService.GetJournalEntryByIdAsync(entry.Id);
        Assert.Equal(JournalStatus.Reversed, updatedOriginal.Status);
    }

    [Fact]
    public async Task ReverseAlreadyReversedJournal_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        var entry = await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Test Entry",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 100m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 100m }
            }
        }, _userId);

        await glService.ReverseJournalEntryAsync(entry.Id, "First reversal", _userId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.ReverseJournalEntryAsync(entry.Id, "Second reversal", _userId));
    }

    [Fact]
    public async Task SaleInvoicePosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Muthu Builders",
            Phone = "9842100000",
            State = "Tamil Nadu",
            StateCode = "33",
            IsActive = true
        };
        context.Customers.Add(customer);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            InvoiceNumber = "TSTP-INV-2026-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 1000m,
            TaxableAmount = 1000m,
            CgstAmount = 90m,
            SgstAmount = 90m,
            IgstAmount = 0m,
            RoundOffAmount = 0m,
            GrandTotal = 1180m,
            PaidAmount = 1180m,
            BalanceDue = 0m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var journal = await glService.PostSaleInvoiceJournalAsync(sale.Id);

        Assert.NotNull(journal);
        Assert.Equal(1180m, journal.TotalDebit);
        Assert.Equal(1180m, journal.TotalCredit);
        Assert.Equal(JournalSourceModule.Sales, journal.SourceModule);
    }

    [Fact]
    public async Task SalesReturnPosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "TSTP-INV-ORIG",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 500m,
            TaxableAmount = 500m,
            CgstAmount = 45m,
            SgstAmount = 45m,
            GrandTotal = 590m,
            PaidAmount = 590m,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(sale);

        var salesReturn = new SalesReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            OriginalSaleId = sale.Id,
            ReturnNumber = "SR-2026-001",
            ReturnDate = DateTime.UtcNow,
            RefundAmount = 590m,
            RefundPaymentMethod = PaymentMethodType.Cash,
            Reason = "Damaged packaging"
        };
        context.SalesReturns.Add(salesReturn);
        await context.SaveChangesAsync();

        var journal = await glService.PostSalesReturnJournalAsync(salesReturn.Id);

        Assert.NotNull(journal);
        Assert.Equal(590m, journal.TotalDebit);
        Assert.Equal(590m, journal.TotalCredit);
    }

    [Fact]
    public async Task CustomerPaymentPosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Kannan Contractors",
            Phone = "9842111111",
            State = "Tamil Nadu",
            StateCode = "33",
            IsActive = true
        };
        context.Customers.Add(customer);

        var payment = new CustomerPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PaymentNumber = "CR-2026-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 5000m,
            AllocatedAmount = 4000m,
            UnallocatedAmount = 1000m,
            PaymentMethod = PaymentMethodType.UPI,
            Status = CustomerPaymentStatus.Active
        };
        context.CustomerPayments.Add(payment);
        await context.SaveChangesAsync();

        var journal = await glService.PostCustomerPaymentJournalAsync(payment.Id);

        Assert.NotNull(journal);
        Assert.Equal(5000m, journal.TotalDebit);
        Assert.Equal(5000m, journal.TotalCredit);
        Assert.Equal(JournalSourceModule.CustomerAR, journal.SourceModule);

        // Bank debit = 5000
        var bankLine = journal.Lines.First(l => l.DebitAmount == 5000m);
        Assert.NotNull(bankLine);

        // AR credit = 4000
        var arLine = journal.Lines.First(l => l.CreditAmount == 4000m);
        Assert.NotNull(arLine);

        // Customer Advance credit = 1000
        var advLine = journal.Lines.First(l => l.CreditAmount == 1000m);
        Assert.NotNull(advLine);
    }

    [Fact]
    public async Task CustomerPaymentReversal_CreatesReversalJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Ravi Enterprises",
            IsActive = true
        };
        context.Customers.Add(customer);

        var payment = new CustomerPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            CustomerId = customer.Id,
            PaymentNumber = "CR-REV-01",
            PaymentDate = DateTime.UtcNow,
            Amount = 1200m,
            AllocatedAmount = 1200m,
            UnallocatedAmount = 0m,
            PaymentMethod = PaymentMethodType.Cash,
            Status = CustomerPaymentStatus.Active
        };
        context.CustomerPayments.Add(payment);
        await context.SaveChangesAsync();

        // 1. Post initial receipt journal
        var origJournal = await glService.PostCustomerPaymentJournalAsync(payment.Id);
        Assert.NotNull(origJournal);

        // 2. Mark reversed in payment table
        payment.Status = CustomerPaymentStatus.Reversed;
        payment.ReversalReason = "Cheque Bounced";
        payment.ReversedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        // 3. Post reversal journal
        var revJournal = await glService.PostCustomerPaymentReversalJournalAsync(payment.Id, "Cheque Bounced", _userId);
        Assert.NotNull(revJournal);
        Assert.Equal(1200m, revJournal.TotalDebit);
        Assert.Equal(1200m, revJournal.TotalCredit);
        Assert.Equal(origJournal.Id, revJournal.ReversalOfJournalEntryId);
    }

    [Fact]
    public async Task SupplierInvoicePosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Asian Paints Depot",
            Phone = "9842122222",
            IsActive = true
        };
        context.Suppliers.Add(supplier);

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "AP-INV-999",
            InternalInvoiceNumber = "SI-2026-001",
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            SubTotal = 10000m,
            TaxableAmount = 10000m,
            TaxAmount = 1800m,
            GrandTotal = 11800m,
            Status = SupplierInvoiceStatus.Posted
        };
        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var journal = await glService.PostSupplierInvoiceJournalAsync(invoice.Id);

        Assert.NotNull(journal);
        Assert.Equal(11800m, journal.TotalDebit);
        Assert.Equal(11800m, journal.TotalCredit);
        Assert.Equal(JournalSourceModule.Purchases, journal.SourceModule);
    }

    [Fact]
    public async Task SupplierReturnPosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Berger Paints",
            IsActive = true
        };
        context.Suppliers.Add(supplier);

        var sReturn = new SupplierReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            ReturnNumber = "SRTN-2026-001",
            ReturnDate = DateTime.UtcNow,
            TotalAmount = 2500m
        };
        context.SupplierReturns.Add(sReturn);
        await context.SaveChangesAsync();

        var journal = await glService.PostSupplierReturnJournalAsync(sReturn.Id);

        Assert.NotNull(journal);
        Assert.Equal(2500m, journal.TotalDebit);
        Assert.Equal(2500m, journal.TotalCredit);
    }

    [Fact]
    public async Task SupplierPaymentPosting_CreatesBalancedJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Ultratech Cement",
            IsActive = true
        };
        context.Suppliers.Add(supplier);

        var payment = new SupplierPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            PaymentNumber = "PV-2026-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 15000m,
            AllocatedAmount = 10000m,
            UnallocatedAmount = 5000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Status = SupplierPaymentStatus.Active
        };
        context.SupplierPayments.Add(payment);
        await context.SaveChangesAsync();

        var journal = await glService.PostSupplierPaymentJournalAsync(payment.Id);

        Assert.NotNull(journal);
        Assert.Equal(15000m, journal.TotalDebit);
        Assert.Equal(15000m, journal.TotalCredit);
        Assert.Equal(JournalSourceModule.SupplierAP, journal.SourceModule);
    }

    [Fact]
    public async Task SupplierPaymentReversal_CreatesReversalJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Pidilite Industries",
            IsActive = true
        };
        context.Suppliers.Add(supplier);

        var payment = new SupplierPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            PaymentNumber = "PV-REV-01",
            PaymentDate = DateTime.UtcNow,
            Amount = 7500m,
            AllocatedAmount = 7500m,
            UnallocatedAmount = 0m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            Status = SupplierPaymentStatus.Active
        };
        context.SupplierPayments.Add(payment);
        await context.SaveChangesAsync();

        // 1. Post original payment journal
        var origJournal = await glService.PostSupplierPaymentJournalAsync(payment.Id);
        Assert.NotNull(origJournal);

        // 2. Mark reversed in payment table
        payment.Status = SupplierPaymentStatus.Reversed;
        payment.ReversalReason = "Voucher Entry Cancelled";
        payment.ReversedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        // 3. Post reversal journal
        var revJournal = await glService.PostSupplierPaymentReversalJournalAsync(payment.Id, "Voucher Entry Cancelled", _userId);
        Assert.NotNull(revJournal);
        Assert.Equal(7500m, revJournal.TotalDebit);
        Assert.Equal(7500m, revJournal.TotalCredit);
        Assert.Equal(origJournal.Id, revJournal.ReversalOfJournalEntryId);
    }

    [Fact]
    public async Task OpeningBalancesPosting_EnforcesBalancedDebitsAndCredits()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var capAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.Capital);

        // 1. Unbalanced opening balance request must fail
        var unbalancedReq = new PostOpeningBalancesRequest
        {
            CompanyId = _companyAId,
            AsOfDate = new DateTime(2026, 4, 1),
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 50000m, CreditAmount = 0m },
                new() { AccountId = capAcc.Id, DebitAmount = 0m, CreditAmount = 40000m } // Unbalanced!
            }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.PostOpeningBalancesAsync(unbalancedReq, _userId));

        // 2. Balanced opening balance request must succeed
        var balancedReq = new PostOpeningBalancesRequest
        {
            CompanyId = _companyAId,
            AsOfDate = new DateTime(2026, 4, 1),
            Notes = "FY 2026-27 Opening Balances",
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 50000m, CreditAmount = 0m },
                new() { AccountId = capAcc.Id, DebitAmount = 0m, CreditAmount = 50000m }
            }
        };

        var result = await glService.PostOpeningBalancesAsync(balancedReq, _userId);

        Assert.NotNull(result);
        Assert.Equal(JournalSourceModule.OpeningBalance, result.SourceModule);
        Assert.Equal(50000m, result.TotalDebit);
        Assert.Equal(50000m, result.TotalCredit);
    }

    [Fact]
    public async Task OpeningBalancesPosting_BlocksDuplicateEntries()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var capAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.Capital);

        var req = new PostOpeningBalancesRequest
        {
            CompanyId = _companyAId,
            AsOfDate = new DateTime(2026, 4, 1),
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 10000m, CreditAmount = 0m },
                new() { AccountId = capAcc.Id, DebitAmount = 0m, CreditAmount = 10000m }
            }
        };

        await glService.PostOpeningBalancesAsync(req, _userId);

        // Attempting to post opening balances again for the same company must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            glService.PostOpeningBalancesAsync(req, _userId));
    }

    [Fact]
    public async Task GeneralLedgerReport_CalculatesRunningBalanceAccurately()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        // Post 1: Inflow 5000
        await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            JournalDate = new DateTime(2026, 5, 1),
            Description = "Cash sale 1",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 5000m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 5000m }
            }
        }, _userId);

        // Post 2: Outflow 1500 (Expense)
        var coa = await glService.GetChartOfAccountsAsync(_companyAId);
        var expenseAcc = coa.Accounts.First(a => a.AccountType == AccountType.Expense);

        await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            JournalDate = new DateTime(2026, 5, 2),
            Description = "Expense payment",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = expenseAcc.Id, DebitAmount = 1500m, CreditAmount = 0m },
                new() { AccountId = cashAcc.Id, DebitAmount = 0m, CreditAmount = 1500m }
            }
        }, _userId);

        // Fetch Cash Account report
        var report = await glService.GetGeneralLedgerReportAsync(new GeneralLedgerFilterDto
        {
            CompanyId = _companyAId,
            AccountId = cashAcc.Id,
            FromDate = new DateTime(2026, 5, 1),
            ToDate = new DateTime(2026, 5, 31)
        });

        Assert.NotNull(report);
        Assert.Equal(2, report.Entries.Count);
        Assert.Equal(5000m, report.Entries[0].RunningBalance);
        Assert.Equal(3500m, report.Entries[1].RunningBalance);
        Assert.Equal(3500m, report.ClosingBalance);
    }

    [Fact]
    public async Task CompanyIsolation_EnsuresDistinctAccountsAndJournals()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyBId);

        var coaA = await glService.GetChartOfAccountsAsync(_companyAId);
        var coaB = await glService.GetChartOfAccountsAsync(_companyBId);

        Assert.NotEmpty(coaA.Accounts);
        Assert.NotEmpty(coaB.Accounts);
        Assert.All(coaA.Accounts, a => Assert.Equal(_companyAId, a.CompanyId));
        Assert.All(coaB.Accounts, a => Assert.Equal(_companyBId, a.CompanyId));

        // Cash account of Company A
        var cashA = coaA.Accounts.First(a => a.SystemRole == SystemAccountRole.CashInHand);
        var salesA = coaA.Accounts.First(a => a.SystemRole == SystemAccountRole.SalesRevenue);

        await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            Description = "Cash sale A",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashA.Id, DebitAmount = 100m, CreditAmount = 0m },
                new() { AccountId = salesA.Id, DebitAmount = 0m, CreditAmount = 100m }
            }
        }, _userId);

        var journalsA = await glService.GetJournalEntriesAsync(_companyAId);
        var journalsB = await glService.GetJournalEntriesAsync(_companyBId);

        Assert.Single(journalsA);
        Assert.Empty(journalsB); // Company B has zero journals!
    }

    [Fact]
    public async Task Reconciliation_VerifiesGeneralLedgerAndControlAccounts()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var reconService = new ReconciliationService(context, _tenantService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var cashAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.CashInHand);
        var salesAcc = await glService.GetSystemAccountAsync(_companyAId, SystemAccountRole.SalesRevenue);

        await glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Description = "Recon Test Entry",
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() { AccountId = cashAcc.Id, DebitAmount = 1000m, CreditAmount = 0m },
                new() { AccountId = salesAcc.Id, DebitAmount = 0m, CreditAmount = 1000m }
            }
        }, _userId);

        var run = await reconService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.GeneralLedger
        }, _userId);

        Assert.NotNull(run);
        Assert.True(run.TotalChecks > 0);
        Assert.Equal(0, run.FailedChecks);
    }
}
