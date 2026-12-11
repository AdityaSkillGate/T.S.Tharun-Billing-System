using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Expenses;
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

public class ExpenseAndCashTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints (33EXLPS0720R1ZW)
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals (33EXLPS0720R2ZV)
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _managerUserId = Guid.NewGuid();
    private readonly Guid _cashierUserId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public ExpenseAndCashTests()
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
            AddressLine1 = "Plot No. 84, Maahin Manzil",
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
            IsActive = true,
            IsMainBranch = true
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
            IsActive = true,
            IsMainBranch = true
        };

        var managerRole = new Role { Id = Guid.NewGuid(), Name = "Branch Manager", Description = "Branch Manager" };
        var cashierRole = new Role { Id = Guid.NewGuid(), Name = "Cashier", Description = "Front Desk Cashier" };

        var managerUser = new User
        {
            Id = _managerUserId,
            TenantId = _tenantId,
            Username = "manager@sermaraj.com",
            Email = "manager@sermaraj.com",
            FullName = "Branch Manager",
            IsActive = true
        };

        var cashierUser = new User
        {
            Id = _cashierUserId,
            TenantId = _tenantId,
            Username = "cashier@sermaraj.com",
            Email = "cashier@sermaraj.com",
            FullName = "Cashier Staff",
            IsActive = true
        };

        var userRole1 = new UserRole { UserId = _managerUserId, RoleId = managerRole.Id, Role = managerRole };
        var userRole2 = new UserRole { UserId = _cashierUserId, RoleId = cashierRole.Id, Role = cashierRole };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchB1);
        context.Roles.AddRange(managerRole, cashierRole);
        context.Users.AddRange(managerUser, cashierUser);
        context.UserRoles.AddRange(userRole1, userRole2);
        context.SaveChanges();

        return context;
    }

    [Fact]
    public async Task EnsureDefaultCategories_SeedsConfigurableExpenseCategories()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var count = await expenseService.EnsureDefaultCategoriesAsync(_companyAId);

        Assert.True(count >= 8);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        Assert.Contains(categories, c => c.CategoryCode == "EXP-RENT");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-ELEC");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-TRANS");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-TELE");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-REP");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-STAFF");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-OFFICE");
        Assert.Contains(categories, c => c.CategoryCode == "EXP-OTHER");
    }

    [Fact]
    public async Task CreateExpense_DraftState_SavesVoucherDetails()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var rentCat = categories.First(c => c.CategoryCode == "EXP-RENT");

        var request = new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = rentCat.Id,
            Payee = "Landlord Shanmugam",
            Description = "Monthly shop rent for Sankarankovil branch",
            Amount = 15000m,
            TaxableAmount = 15000m,
            PaymentMethod = ExpensePaymentMethod.Cash,
            SubmitImmediately = false
        };

        var voucher = await expenseService.CreateExpenseAsync(request, _cashierUserId);

        Assert.NotNull(voucher);
        Assert.Equal(ExpenseStatus.Draft, voucher.Status);
        Assert.StartsWith("EXP-", voucher.VoucherNumber);
        Assert.Equal(15000m, voucher.Amount);
        Assert.Equal("Landlord Shanmugam", voucher.Payee);
        Assert.Null(voucher.ApprovedByUserId);
        Assert.Null(voucher.JournalEntryId);
    }

    [Fact]
    public async Task ApproveExpense_PostsBalancedGLJournal_And_UpdatesCashBalance()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);
        var initialCashBalance = cashAcc.CurrentBalance;

        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var officeCat = categories.First(c => c.CategoryCode == "EXP-OFFICE");

        var request = new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = officeCat.Id,
            Payee = "Sri Meenakshi Stationers",
            Description = "Printing paper and register books",
            Amount = 1200m,
            TaxableAmount = 1200m,
            PaymentMethod = ExpensePaymentMethod.Cash,
            CashBankAccountId = cashAcc.Id,
            SubmitImmediately = true
        };

        var draft = await expenseService.CreateExpenseAsync(request, _cashierUserId);
        Assert.Equal(ExpenseStatus.Submitted, draft.Status);

        var posted = await expenseService.ApproveAndPostExpenseAsync(draft.Id, _managerUserId);

        Assert.Equal(ExpenseStatus.Posted, posted.Status);
        Assert.NotNull(posted.ApprovedByUserId);
        Assert.NotNull(posted.JournalEntryId);

        // Check GL Journal is balanced
        var journal = await glService.GetJournalEntryByIdAsync(posted.JournalEntryId!.Value);
        Assert.NotNull(journal);
        Assert.Equal(posted.Amount, journal.TotalDebit);
        Assert.Equal(posted.Amount, journal.TotalCredit);
        Assert.Equal(JournalSourceModule.Expenses, journal.SourceModule);

        // Check cash account reduced
        var updatedCashAcc = await cashBankService.GetAccountByIdAsync(cashAcc.Id);
        Assert.Equal(initialCashBalance - 1200m, updatedCashAcc.CurrentBalance);
    }

    [Fact]
    public async Task ApproveExpense_WithClaimableGst_SplitsTaxDebitLines()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var elecCat = categories.First(c => c.CategoryCode == "EXP-ELEC");

        var request = new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = elecCat.Id,
            Payee = "TNEB Commercial Power",
            Description = "Commercial electrical installation bill with GST",
            Amount = 11800m,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IsGstClaimable = true,
            PaymentMethod = ExpensePaymentMethod.Cash,
            CashBankAccountId = cashAcc.Id,
            SubmitImmediately = true
        };

        var voucher = await expenseService.CreateExpenseAsync(request, _cashierUserId);
        var posted = await expenseService.ApproveAndPostExpenseAsync(voucher.Id, _managerUserId);

        Assert.Equal(ExpenseStatus.Posted, posted.Status);

        var journal = await glService.GetJournalEntryByIdAsync(posted.JournalEntryId!.Value);
        Assert.NotNull(journal);
        Assert.Equal(11800m, journal.TotalDebit);
        Assert.Equal(11800m, journal.TotalCredit);

        // Verify journal has expense debit (10000), input CGST debit (900), input SGST debit (900), and cash credit (11800)
        var debitLines = journal.Lines.Where(l => l.DebitAmount > 0).ToList();
        Assert.Equal(3, debitLines.Count);
        Assert.Contains(debitLines, l => l.DebitAmount == 10000m);
        Assert.Contains(debitLines, l => l.DebitAmount == 900m);

        var creditLines = journal.Lines.Where(l => l.CreditAmount > 0).ToList();
        Assert.Single(creditLines);
        Assert.Equal(11800m, creditLines[0].CreditAmount);
    }

    [Fact]
    public async Task RejectExpense_RequiresReason_And_PreventsPosting()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var welfareCat = categories.First(c => c.CategoryCode == "EXP-STAFF");

        var voucher = await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = welfareCat.Id,
            Payee = "Hotel Annapoorna",
            Description = "Staff refreshments bill",
            Amount = 3500m,
            SubmitImmediately = true
        }, _cashierUserId);

        // Rejecting without reason should fail
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.RejectExpenseAsync(voucher.Id, new RejectExpenseRequest { Reason = "  " }, _managerUserId));

        // Reject with valid reason
        var rejected = await expenseService.RejectExpenseAsync(voucher.Id, new RejectExpenseRequest
        {
            Reason = "Bill copy missing stamp and authorized signatory"
        }, _managerUserId);

        Assert.Equal(ExpenseStatus.Rejected, rejected.Status);
        Assert.Contains("stamp", rejected.RejectionReason);
        Assert.Null(rejected.JournalEntryId);

        // Trying to approve a rejected voucher should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.ApproveAndPostExpenseAsync(voucher.Id, _managerUserId));
    }

    [Fact]
    public async Task ReverseExpense_ReversesGLJournal_And_ReimbursesAccount()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var repCat = categories.First(c => c.CategoryCode == "EXP-REP");

        var initialBalance = cashAcc.CurrentBalance;

        var voucher = await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = repCat.Id,
            Payee = "Murugan Electricals",
            Description = "Motor rewinding advance payment",
            Amount = 2500m,
            PaymentMethod = ExpensePaymentMethod.Cash,
            CashBankAccountId = cashAcc.Id,
            SubmitImmediately = true,
            PostImmediatelyIfAuthorized = true
        }, _managerUserId);

        Assert.Equal(ExpenseStatus.Posted, voucher.Status);
        var balanceAfterPosting = (await cashBankService.GetAccountByIdAsync(cashAcc.Id)).CurrentBalance;
        Assert.Equal(initialBalance - 2500m, balanceAfterPosting);

        // Reverse the expense
        var reversed = await expenseService.ReverseExpenseAsync(voucher.Id, new ReverseExpenseRequest
        {
            Reason = "Duplicate voucher entered; vendor refunded in cash"
        }, _managerUserId);

        Assert.Equal(ExpenseStatus.Reversed, reversed.Status);
        Assert.Equal("Duplicate voucher entered; vendor refunded in cash", reversed.ReversalReason);

        // Cash account reimbursed
        var balanceAfterReversal = (await cashBankService.GetAccountByIdAsync(cashAcc.Id)).CurrentBalance;
        Assert.Equal(initialBalance, balanceAfterReversal);
    }

    [Fact]
    public async Task PostedExpense_CannotBeEdited_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);

        var voucher = await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = categories[0].Id,
            Payee = "Test Vendor",
            Description = "Immutable test",
            Amount = 500m,
            PaymentMethod = ExpensePaymentMethod.Cash,
            CashBankAccountId = cashAcc.Id,
            SubmitImmediately = true,
            PostImmediatelyIfAuthorized = true
        }, _managerUserId);

        Assert.Equal(ExpenseStatus.Posted, voucher.Status);

        // Modifying posted voucher must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.UpdateExpenseAsync(voucher.Id, new UpdateExpenseVoucherRequest
            {
                Amount = 800m,
                Description = "Tampered description"
            }, _managerUserId));
    }

    [Fact]
    public async Task PettyCash_Replenish_IncreasesFundBalance()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);
        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);

        var fund = await expenseService.EnsureDefaultPettyCashFundAsync(_companyAId, _branchA1Id);
        var initialFundBalance = fund.CurrentBalance;
        var initialCashDrawerBalance = cashAcc.CurrentBalance;

        var replenishment = await expenseService.ReplenishPettyCashAsync(new ReplenishPettyCashRequest
        {
            PettyCashFundId = fund.Id,
            Amount = 3000m,
            SourceCashBankAccountId = cashAcc.Id,
            Description = "Weekly petty cash float replenishment"
        }, _managerUserId);

        Assert.NotNull(replenishment);
        Assert.Equal(PettyCashTransactionType.Replenishment, (PettyCashTransactionType)replenishment.TransactionType);
        Assert.Equal(3000m, replenishment.Amount);
        Assert.Equal(initialFundBalance + 3000m, replenishment.RunningBalance);

        // Verify fund entity balance
        var updatedFund = await expenseService.GetPettyCashFundByIdAsync(fund.Id);
        Assert.Equal(initialFundBalance + 3000m, updatedFund.CurrentBalance);

        // Cash drawer should be credited
        var updatedCashAcc = await cashBankService.GetAccountByIdAsync(cashAcc.Id);
        Assert.Equal(initialCashDrawerBalance - 3000m, updatedCashAcc.CurrentBalance);
    }

    [Fact]
    public async Task PettyCash_ExpenseDisbursement_ReducesFundBalance()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var fund = await expenseService.EnsureDefaultPettyCashFundAsync(_companyAId, _branchA1Id);
        var initialBalance = fund.CurrentBalance;

        var categories = await expenseService.GetCategoriesAsync(_companyAId);
        var transCat = categories.First(c => c.CategoryCode == "EXP-TRANS");

        var voucher = await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = transCat.Id,
            Payee = "Auto Rickshaw Fare",
            Description = "Goods delivery to customer",
            Amount = 350m,
            PaymentMethod = ExpensePaymentMethod.PettyCash,
            SubmitImmediately = true,
            PostImmediatelyIfAuthorized = true
        }, _managerUserId);

        Assert.Equal(ExpenseStatus.Posted, voucher.Status);

        var updatedFund = await expenseService.GetPettyCashFundByIdAsync(fund.Id);
        Assert.Equal(initialBalance - 350m, updatedFund.CurrentBalance);

        // Verify ledger transactions
        var txs = await expenseService.GetPettyCashTransactionsAsync(fund.Id);
        var disbursement = txs.FirstOrDefault(t => t.VoucherNumber == voucher.VoucherNumber);
        Assert.NotNull(disbursement);
        Assert.Equal(PettyCashTransactionType.ExpenseDisbursement, (PettyCashTransactionType)disbursement!.TransactionType);
        Assert.Equal(350m, disbursement.Amount);
    }

    [Fact]
    public async Task PettyCash_CashCount_IdentifiesShortageOrExcess()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var fund = await expenseService.EnsureDefaultPettyCashFundAsync(_companyAId, _branchA1Id);
        // Default fund balance is 5000.
        // Physical count reports 4850 => shortage of 150.
        var count = await expenseService.RecordPettyCashCountAsync(new RecordPettyCashCountRequest
        {
            PettyCashFundId = fund.Id,
            CountDate = DateTime.UtcNow,
            PhysicalCashCount = 4850m,
            Notes = "Found Rs 150 shortage at closing inspection"
        }, _managerUserId);

        Assert.Equal(5000m, count.ExpectedCash);
        Assert.Equal(4850m, count.PhysicalCashCount);
        Assert.Equal(-150m, count.Discrepancy);

        // Verify DiscrepancyAdjustment transaction recorded without silent balance change
        var txs = await expenseService.GetPettyCashTransactionsAsync(fund.Id);
        Assert.Contains(txs, t => t.TransactionType == PettyCashTransactionType.DiscrepancyAdjustment && t.Amount == -150m);
    }

    [Fact]
    public async Task DailyClosing_Preview_CalculatesLiveCashParameters()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var today = DateTime.UtcNow.Date;

        // Add a cash sale
        var cashSale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-CASH-001",
            InvoiceDate = today.AddHours(10),
            GrandTotal = 2500m,
            PaidAmount = 2500m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(cashSale);

        // Add a customer cash receipt
        var custPayment = new CustomerPayment
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            PaymentNumber = "REC-CASH-001",
            PaymentDate = today.AddHours(11),
            Amount = 1500m,
            PaymentMethod = PaymentMethodType.Cash,
            Status = CustomerPaymentStatus.Active
        };
        context.CustomerPayments.Add(custPayment);

        // Add cash addition in cash drawer
        var drawerAddition = new CashDrawerAuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ActionType = CashDrawerActionType.CashAddition,
            ActionDate = today.AddHours(12),
            Amount = 500m,
            RunningBalance = 4500m,
            UserId = _managerUserId,
            Description = "Floated extra change from personal vault"
        };
        context.CashDrawerAuditLogs.Add(drawerAddition);

        context.SaveChanges();

        var preview = await expenseService.PreviewDailyClosingAsync(_companyAId, _branchA1Id, today);

        Assert.Equal(2500m, preview.CashSales);
        Assert.Equal(1500m, preview.CashCustomerReceipts);
        Assert.Equal(500m, preview.CashAdditions);
        Assert.Equal(preview.OpeningCash + 2500m + 1500m + 500m, preview.ExpectedClosingCash);
    }

    [Fact]
    public async Task DailyClosing_ExcludesNonCashSales_FromPhysicalCash()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var today = DateTime.UtcNow.Date;

        // Cash sale: Rs 1200
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-CASH-99",
            InvoiceDate = today.AddHours(9),
            GrandTotal = 1200m,
            PaidAmount = 1200m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Status = SaleStatus.Completed
        });

        // UPI sale: Rs 4500 (must be strictly excluded from physical cash drawer count)
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-UPI-99",
            InvoiceDate = today.AddHours(10),
            GrandTotal = 4500m,
            PaidAmount = 4500m,
            PrimaryPaymentMethod = PaymentMethodType.UPI,
            Status = SaleStatus.Completed
        });

        // Card sale: Rs 3000
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-CARD-99",
            InvoiceDate = today.AddHours(11),
            GrandTotal = 3000m,
            PaidAmount = 3000m,
            PrimaryPaymentMethod = PaymentMethodType.Card,
            Status = SaleStatus.Completed
        });

        context.SaveChanges();

        var preview = await expenseService.PreviewDailyClosingAsync(_companyAId, _branchA1Id, today);

        // Only physical cash sale is included
        Assert.Equal(1200m, preview.CashSales);
    }

    [Fact]
    public async Task DailyClosing_Submit_LocksClosedDay()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var today = DateTime.UtcNow.Date;

        var closing = await expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ClosingDate = today,
            PhysicalCashCount = 5000m,
            Notes = "End of day branch cash verified"
        }, _managerUserId);

        Assert.NotNull(closing);
        Assert.Equal(DailyClosingStatus.Closed, closing.Status);
        Assert.StartsWith("DBC-", closing.ClosingNumber);
        Assert.Equal(5000m, closing.PhysicalCashCount);
        Assert.NotNull(closing.ClosedAt);

        // Submitting another closing for the same date throws InvalidOperationException
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
            {
                CompanyId = _companyAId,
                BranchId = _branchA1Id,
                ClosingDate = today,
                PhysicalCashCount = 5200m
            }, _managerUserId));
    }

    [Fact]
    public async Task DailyClosing_ModifyClosedDay_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var today = DateTime.UtcNow.Date;

        // Close today
        await expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ClosingDate = today,
            PhysicalCashCount = 2000m
        }, _managerUserId);

        // Verify closed day throws if trying to add drawer cash
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.RecordCashDrawerActionAsync(new CashDrawerActionRequest
            {
                CompanyId = _companyAId,
                BranchId = _branchA1Id,
                ActionType = CashDrawerActionType.CashAddition,
                Amount = 500m,
                Description = "Attempted addition after closing"
            }, _managerUserId));
    }

    [Fact]
    public async Task DailyClosing_Reopen_RequiresManagerPermissionAndReason()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var today = DateTime.UtcNow.Date;

        var closing = await expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ClosingDate = today,
            PhysicalCashCount = 3000m
        }, _managerUserId);

        // Reopening without reason throws InvalidOperationException
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            expenseService.ReopenDailyClosingAsync(closing.Id, new ReopenDailyClosingRequest
            {
                Reason = "  "
            }, _managerUserId));

        // Reopening by unauthorized cashier throws UnauthorizedAccessException
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            expenseService.ReopenDailyClosingAsync(closing.Id, new ReopenDailyClosingRequest
            {
                Reason = "Cashier wants to change numbers"
            }, _cashierUserId));

        // Reopening by manager with reason succeeds
        var reopened = await expenseService.ReopenDailyClosingAsync(closing.Id, new ReopenDailyClosingRequest
        {
            Reason = "Forgot to record evening transport expense before closing"
        }, _managerUserId);

        Assert.Equal(DailyClosingStatus.Reopened, reopened.Status);
        Assert.Equal("Branch Manager", reopened.ReopenedByUserName);
        Assert.Contains("transport expense", reopened.ReopenReason);

        // Verify audit log created
        var auditLogs = await expenseService.GetCashDrawerAuditLogsAsync(_companyAId, _branchA1Id, today);
        Assert.Contains(auditLogs, l => l.Description.Contains("reopened", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task DailyClosing_ShortageOrExcess_RecordedAsDiscrepancy()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);

        var today = DateTime.UtcNow.Date;

        // Preview will report default expected closing cash (e.g. 0 if no sales)
        var preview = await expenseService.PreviewDailyClosingAsync(_companyAId, _branchA1Id, today);
        var expected = preview.ExpectedClosingCash;

        // Cashier reports Rs 350 less than expected
        var closing = await expenseService.SubmitDailyClosingAsync(new SubmitDailyClosingRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ClosingDate = today,
            PhysicalCashCount = expected - 350m,
            Notes = "Shortage noted during EOD denomination count"
        }, _managerUserId);

        Assert.Equal(-350m, closing.Discrepancy);

        // Discrepancy report includes this branch closing shortage
        var discrepancies = await expenseService.GetCashDiscrepancyReportAsync(_companyAId, _branchA1Id, today.AddDays(-1), today.AddDays(1));
        Assert.NotEmpty(discrepancies.ClosingsWithDiscrepancies);
        Assert.Equal(-350m, discrepancies.ClosingsWithDiscrepancies[0].Discrepancy);
    }

    [Fact]
    public async Task ReconciliationService_AuditsExpensesAndDailyClosings()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var expenseService = new ExpenseAndCashService(context, _tenantService, glService);
        var reconService = new ReconciliationService(context, _tenantService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await expenseService.EnsureDefaultCategoriesAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash && a.BranchId == _branchA1Id);
        var categories = await expenseService.GetCategoriesAsync(_companyAId);

        // Create and post an expense
        await expenseService.CreateExpenseAsync(new CreateExpenseVoucherRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = categories[0].Id,
            Payee = "Post Office",
            Description = "Speed post courier charges",
            Amount = 180m,
            PaymentMethod = ExpensePaymentMethod.Cash,
            CashBankAccountId = cashAcc.Id,
            SubmitImmediately = true,
            PostImmediatelyIfAuthorized = true
        }, _managerUserId);

        // Run reconciliation
        var run = await reconService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.ExpensesAndClosing
        }, _managerUserId);

        Assert.NotNull(run);
        Assert.True(run.TotalChecks > 0);
        Assert.Equal(0, run.FailedChecks);
    }
}
