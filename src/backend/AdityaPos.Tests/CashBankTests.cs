using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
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

public class CashBankTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints (33EXLPS0720R1ZW)
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals (33EXLPS0720R2ZV)
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _userId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public CashBankTests()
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
    public async Task EnsureDefaultAccounts_SeedsCashAndBankAccounts()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);

        var count = await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        Assert.True(count >= 3);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        Assert.Contains(accounts, a => a.AccountType == CashBankAccountType.Cash);
        Assert.Contains(accounts, a => a.AccountType == CashBankAccountType.Bank);
        Assert.Contains(accounts, a => a.AccountType == CashBankAccountType.UPI);

        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash);
        Assert.NotNull(cashAcc.BranchId);
        Assert.Equal(_branchA1Id, cashAcc.BranchId);

        var bankAcc = accounts.First(a => a.AccountType == CashBankAccountType.Bank);
        Assert.Null(bankAcc.BranchId); // Company-level bank account
        Assert.Equal("XXXX-XXXX-7565", bankAcc.AccountNumberMasked);
    }

    [Fact]
    public async Task CreateAccount_ValidatesUniqueAccountCodeAndMasksNumber()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);

        var accountDto = await cashBankService.CreateAccountAsync(new CreateCashBankAccountRequest
        {
            CompanyId = _companyAId,
            AccountCode = "BANK-HDFC-01",
            AccountName = "HDFC Bank Current A/C",
            AccountType = CashBankAccountType.Bank,
            BankName = "HDFC Bank",
            AccountNumber = "50200012345678",
            IFSC = "HDFC0001234",
            BankBranchName = "Sankarankovil",
            OpeningBalance = 25000m
        });

        Assert.NotNull(accountDto);
        Assert.Equal("XXXX-XXXX-5678", accountDto.AccountNumberMasked);
        Assert.Equal(25000m, accountDto.CurrentBalance);

        // Attempt duplicate account code
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cashBankService.CreateAccountAsync(new CreateCashBankAccountRequest
            {
                CompanyId = _companyAId,
                AccountCode = "BANK-HDFC-01",
                AccountName = "Duplicate HDFC",
                AccountType = CashBankAccountType.Bank
            }));
    }

    [Fact]
    public async Task RecordSalePayment_CashPayment_CreatesCashBankTransaction()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "TSTP-INV-2026-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 2000m,
            TaxableAmount = 2000m,
            GrandTotal = 2360m,
            PaidAmount = 2360m,
            BalanceDue = 0m,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            CustomerName = "Murugan Hardware",
            UserId = _userId,
            Status = SaleStatus.Completed
        };
        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var tx = await cashBankService.RecordSalePaymentAsync(sale, _userId);

        Assert.NotNull(tx);
        Assert.Equal(CashBankTransactionType.Receipt, tx.TransactionType);
        Assert.Equal(2360m, tx.DebitAmount);
        Assert.Equal(0m, tx.CreditAmount);

        var account = await cashBankService.GetAccountByIdAsync(tx.CashBankAccountId);
        Assert.Equal(2360m, account.CurrentBalance);
    }

    [Fact]
    public async Task RecordCustomerPayment_And_Reversal_UpdatesCashBankLedger()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Siva Traders",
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
            PaymentNumber = "CP-2026-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 5000m,
            PaymentMethod = PaymentMethodType.UPI,
            Status = CustomerPaymentStatus.Active
        };
        context.CustomerPayments.Add(payment);
        await context.SaveChangesAsync();

        // 1. Record receipt
        var tx = await cashBankService.RecordCustomerPaymentAsync(payment, _userId);
        Assert.NotNull(tx);
        Assert.Equal(CashBankTransactionType.Receipt, tx.TransactionType);
        Assert.Equal(5000m, tx.DebitAmount);

        var bankAccount = await cashBankService.GetAccountByIdAsync(tx.CashBankAccountId);
        Assert.Equal(5000m, bankAccount.CurrentBalance);

        // 2. Record reversal
        var revTx = await cashBankService.RecordCustomerPaymentReversalAsync(payment, "Customer cheque bounced", _userId);
        Assert.NotNull(revTx);
        Assert.Equal(CashBankTransactionType.Reversal, revTx.TransactionType);
        Assert.Equal(5000m, revTx.CreditAmount); // Funds out

        var updatedAccount = await cashBankService.GetAccountByIdAsync(tx.CashBankAccountId);
        Assert.Equal(0m, updatedAccount.CurrentBalance); // Restored
    }

    [Fact]
    public async Task RecordSupplierPayment_And_Reversal_UpdatesCashBankLedger()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Name = "Asian Paints Depot",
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
            PaymentNumber = "SP-2026-001",
            PaymentDate = DateTime.UtcNow,
            Amount = 15000m,
            PaymentMethod = SupplierPaymentMethod.BankTransfer,
            ReferenceNumber = "UTR-9876543210",
            Status = SupplierPaymentStatus.Active
        };
        context.SupplierPayments.Add(payment);
        await context.SaveChangesAsync();

        // 1. Record Payment
        var tx = await cashBankService.RecordSupplierPaymentAsync(payment, _userId);
        Assert.NotNull(tx);
        Assert.Equal(CashBankTransactionType.Payment, tx.TransactionType);
        Assert.Equal(15000m, tx.CreditAmount);

        var account = await cashBankService.GetAccountByIdAsync(tx.CashBankAccountId);
        Assert.Equal(-15000m, account.CurrentBalance);

        // 2. Record Reversal
        var revTx = await cashBankService.RecordSupplierPaymentReversalAsync(payment, "Incorrect vendor payout", _userId);
        Assert.NotNull(revTx);
        Assert.Equal(CashBankTransactionType.Reversal, revTx.TransactionType);
        Assert.Equal(15000m, revTx.DebitAmount);

        var restoredAccount = await cashBankService.GetAccountByIdAsync(tx.CashBankAccountId);
        Assert.Equal(0m, restoredAccount.CurrentBalance);
    }

    [Fact]
    public async Task InternalTransfer_CashToBank_CreatesBalancedContraGLJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash);
        var bankAcc = accounts.First(a => a.AccountType == CashBankAccountType.Bank);

        var transfer = await cashBankService.CreateInternalTransferAsync(new CreateInternalTransferRequest
        {
            CompanyId = _companyAId,
            SourceAccountId = cashAcc.Id,
            DestinationAccountId = bankAcc.Id,
            Amount = 10000m,
            TransferDate = DateTime.UtcNow,
            ReferenceNumber = "DEP-SKL-01",
            Notes = "Daily cash collection deposited to Indian Bank"
        }, _userId);

        Assert.NotNull(transfer);
        Assert.Equal(InternalTransferStatus.Completed, transfer.Status);
        Assert.NotNull(transfer.JournalEntryId);

        // Verify balances
        var updatedCash = await cashBankService.GetAccountByIdAsync(cashAcc.Id);
        var updatedBank = await cashBankService.GetAccountByIdAsync(bankAcc.Id);
        Assert.Equal(-10000m, updatedCash.CurrentBalance);
        Assert.Equal(10000m, updatedBank.CurrentBalance);

        // Verify GL Journal
        var journal = await glService.GetJournalEntryByIdAsync(transfer.JournalEntryId.Value);
        Assert.NotNull(journal);
        Assert.Equal(JournalStatus.Posted, journal.Status);
        Assert.Equal(10000m, journal.TotalDebit);
        Assert.Equal(10000m, journal.TotalCredit);

        // Contra entries: Dr. Bank, Cr. Cash
        var debitLine = journal.Lines.First(l => l.DebitAmount == 10000m);
        var creditLine = journal.Lines.First(l => l.CreditAmount == 10000m);
        Assert.Equal(bankAcc.LinkedGeneralLedgerAccountId, debitLine.AccountId);
        Assert.Equal(cashAcc.LinkedGeneralLedgerAccountId, creditLine.AccountId);
    }

    [Fact]
    public async Task InternalTransfer_BankToCash_CreatesBalancedContraGLJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash);
        var bankAcc = accounts.First(a => a.AccountType == CashBankAccountType.Bank);

        var transfer = await cashBankService.CreateInternalTransferAsync(new CreateInternalTransferRequest
        {
            CompanyId = _companyAId,
            SourceAccountId = bankAcc.Id,
            DestinationAccountId = cashAcc.Id,
            Amount = 5000m,
            TransferDate = DateTime.UtcNow,
            ReferenceNumber = "CHQ-10025",
            Notes = "Cheque encashment for petty cash"
        }, _userId);

        Assert.NotNull(transfer);
        Assert.NotNull(transfer.JournalEntryId);

        var journal = await glService.GetJournalEntryByIdAsync(transfer.JournalEntryId.Value);
        Assert.NotNull(journal);
        Assert.Equal(5000m, journal.TotalDebit);
        Assert.Equal(5000m, journal.TotalCredit);

        // Contra: Dr. Cash, Cr. Bank
        var debitLine = journal.Lines.First(l => l.DebitAmount == 5000m);
        var creditLine = journal.Lines.First(l => l.CreditAmount == 5000m);
        Assert.Equal(cashAcc.LinkedGeneralLedgerAccountId, debitLine.AccountId);
        Assert.Equal(bankAcc.LinkedGeneralLedgerAccountId, creditLine.AccountId);
    }

    [Fact]
    public async Task InternalTransfer_SameAccount_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cashBankService.CreateInternalTransferAsync(new CreateInternalTransferRequest
            {
                CompanyId = _companyAId,
                SourceAccountId = cashAcc.Id,
                DestinationAccountId = cashAcc.Id,
                Amount = 1000m,
                TransferDate = DateTime.UtcNow
            }, _userId));
    }

    [Fact]
    public async Task InternalTransfer_CrossCompany_ThrowsInvalidOperationException()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyBId);

        var accountsA = await cashBankService.GetAccountsAsync(_companyAId);
        var accountsB = await cashBankService.GetAccountsAsync(_companyBId);
        var cashA = accountsA.First(a => a.AccountType == CashBankAccountType.Cash);
        var bankB = accountsB.First(a => a.AccountType == CashBankAccountType.Bank);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cashBankService.CreateInternalTransferAsync(new CreateInternalTransferRequest
            {
                CompanyId = _companyAId,
                SourceAccountId = cashA.Id,
                DestinationAccountId = bankB.Id,
                Amount = 1000m,
                TransferDate = DateTime.UtcNow
            }, _userId));
    }

    [Fact]
    public async Task CancelInternalTransfer_ReversesGLJournalAndInvertsBalances()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var accounts = await cashBankService.GetAccountsAsync(_companyAId);
        var cashAcc = accounts.First(a => a.AccountType == CashBankAccountType.Cash);
        var bankAcc = accounts.First(a => a.AccountType == CashBankAccountType.Bank);

        var transfer = await cashBankService.CreateInternalTransferAsync(new CreateInternalTransferRequest
        {
            CompanyId = _companyAId,
            SourceAccountId = cashAcc.Id,
            DestinationAccountId = bankAcc.Id,
            Amount = 3000m,
            TransferDate = DateTime.UtcNow
        }, _userId);

        // Cancel
        var cancelled = await cashBankService.CancelInternalTransferAsync(transfer.Id, "Deposit slip rejected by cashier", _userId);
        Assert.Equal(InternalTransferStatus.Cancelled, cancelled.Status);

        // Balances restored to 0
        var cashAfter = await cashBankService.GetAccountByIdAsync(cashAcc.Id);
        var bankAfter = await cashBankService.GetAccountByIdAsync(bankAcc.Id);
        Assert.Equal(0m, cashAfter.CurrentBalance);
        Assert.Equal(0m, bankAfter.CurrentBalance);

        // Original Journal reversed
        var origJournal = await glService.GetJournalEntryByIdAsync(transfer.JournalEntryId!.Value);
        Assert.Equal(JournalStatus.Reversed, origJournal.Status);
    }

    [Fact]
    public async Task RecordBankAdjustment_BankCharge_PostsBalancedGLJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var tx = await cashBankService.CreateBankAdjustmentAsync(new CreateBankAdjustmentRequest
        {
            CashBankAccountId = bankAcc.Id,
            TransactionType = CashBankTransactionType.BankCharge,
            Amount = 250m,
            TransactionDate = DateTime.UtcNow,
            ReferenceNumber = "CHG-SMS-Q3",
            Description = "Quarterly SMS and ATM maintenance charges"
        }, _userId);

        Assert.NotNull(tx);
        Assert.Equal(CashBankTransactionType.BankCharge, tx.TransactionType);
        Assert.Equal(250m, tx.CreditAmount); // Funds out
        Assert.NotNull(tx.JournalEntryId);

        var updatedBank = await cashBankService.GetAccountByIdAsync(bankAcc.Id);
        Assert.Equal(-250m, updatedBank.CurrentBalance);

        // Check GL Journal: Dr. Bank Charges, Cr. Bank A/C
        var journal = await glService.GetJournalEntryByIdAsync(tx.JournalEntryId.Value);
        Assert.NotNull(journal);
        Assert.Equal(250m, journal.TotalDebit);
        Assert.Equal(250m, journal.TotalCredit);
    }

    [Fact]
    public async Task RecordBankAdjustment_InterestReceived_PostsBalancedGLJournal()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var tx = await cashBankService.CreateBankAdjustmentAsync(new CreateBankAdjustmentRequest
        {
            CashBankAccountId = bankAcc.Id,
            TransactionType = CashBankTransactionType.Interest,
            Amount = 1200m,
            TransactionDate = DateTime.UtcNow,
            ReferenceNumber = "INT-CR-NOV",
            Description = "Savings/Auto-Sweep deposit interest"
        }, _userId);

        Assert.NotNull(tx);
        Assert.Equal(CashBankTransactionType.Interest, tx.TransactionType);
        Assert.Equal(1200m, tx.DebitAmount); // Funds in

        var updatedBank = await cashBankService.GetAccountByIdAsync(bankAcc.Id);
        Assert.Equal(1200m, updatedBank.CurrentBalance);
        Assert.NotNull(tx.JournalEntryId);

        // Check GL Journal: Dr. Bank A/C, Cr. Other Income
        var journal = await glService.GetJournalEntryByIdAsync(tx.JournalEntryId!.Value);
        Assert.NotNull(journal);
        Assert.Equal(1200m, journal.TotalDebit);
        Assert.Equal(1200m, journal.TotalCredit);
    }

    [Fact]
    public async Task ImportBankStatementCsv_ParsesAndInsertsLines()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var csv = @"Date,Description,Reference,Debit,Credit,Balance
25/11/2026,UPI-SWIGGY-COLLECTION,REF1001,0.00,1500.00,51500.00
26/11/2026,SMS ALERT CHARGES,CHG001,50.00,0.00,51450.00
27/11/2026,VENDOR NEFT PAYOUT,NEFT999,10000.00,0.00,41450.00";

        var result = await cashBankService.ImportBankStatementCsvAsync(new BankStatementImportRequest
        {
            CashBankAccountId = bankAcc.Id,
            CsvContent = csv,
            DateFormat = "dd/MM/yyyy"
        }, _userId);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalLinesRead);
        Assert.Equal(3, result.SuccessfullyImported);
        Assert.Equal(0, result.DuplicatesSkipped);
    }

    [Fact]
    public async Task ImportBankStatementCsv_DuplicateImport_SkipsExistingHashes()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var csv = @"Date,Description,Reference,Debit,Credit,Balance
25/11/2026,UPI-SWIGGY-COLLECTION,REF1001,0.00,1500.00,51500.00
26/11/2026,SMS ALERT CHARGES,CHG001,50.00,0.00,51450.00";

        // First import
        await cashBankService.ImportBankStatementCsvAsync(new BankStatementImportRequest
        {
            CashBankAccountId = bankAcc.Id,
            CsvContent = csv,
            DateFormat = "dd/MM/yyyy"
        }, _userId);

        // Second import with same content
        var reimportResult = await cashBankService.ImportBankStatementCsvAsync(new BankStatementImportRequest
        {
            CashBankAccountId = bankAcc.Id,
            CsvContent = csv,
            DateFormat = "dd/MM/yyyy"
        }, _userId);

        Assert.Equal(2, reimportResult.TotalLinesRead);
        Assert.Equal(0, reimportResult.SuccessfullyImported);
        Assert.Equal(2, reimportResult.DuplicatesSkipped);
    }

    [Fact]
    public async Task BankReconciliation_Start_CalculatesInitialDifference()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var recon = await cashBankService.StartBankReconciliationAsync(new StartBankReconciliationRequest
        {
            CashBankAccountId = bankAcc.Id,
            StatementStartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            StatementEndDate = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc),
            StatementOpeningBalance = 10000m,
            StatementClosingBalance = 25000m,
            Notes = "November 2026 Reconciliation"
        }, _userId);

        Assert.NotNull(recon);
        Assert.Equal(BankReconciliationStatus.Draft, recon.Status);
        Assert.Equal(10000m, recon.StatementOpeningBalance);
        Assert.Equal(25000m, recon.StatementClosingBalance);
        Assert.Equal(0m, recon.BookBalance);
        Assert.Equal(25000m, recon.ReconciliationDifference);
    }

    [Fact]
    public async Task BankReconciliation_MatchAndUnmatch_UpdatesStatementAndLedgerStatus()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        // 1. Import statement line
        var csv = @"Date,Description,Reference,Debit,Credit,Balance
15/11/2026,Direct UPI Inward,UPI-12345,0.00,5000.00,15000.00";

        await cashBankService.ImportBankStatementCsvAsync(new BankStatementImportRequest
        {
            CashBankAccountId = bankAcc.Id,
            CsvContent = csv,
            DateFormat = "dd/MM/yyyy"
        }, _userId);

        // 2. Start reconciliation
        var recon = await cashBankService.StartBankReconciliationAsync(new StartBankReconciliationRequest
        {
            CashBankAccountId = bankAcc.Id,
            StatementStartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            StatementEndDate = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc),
            StatementOpeningBalance = 10000m,
            StatementClosingBalance = 15000m
        }, _userId);

        // 3. Create ERP transaction
        var erpTx = await cashBankService.CreateBankAdjustmentAsync(new CreateBankAdjustmentRequest
        {
            CashBankAccountId = bankAcc.Id,
            TransactionType = CashBankTransactionType.Receipt,
            Amount = 5000m,
            TransactionDate = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc),
            ReferenceNumber = "UPI-12345",
            Description = "Direct UPI Inward"
        }, _userId);

        var reconDetailed = await cashBankService.GetBankReconciliationByIdAsync(recon.Id);
        var stmtLine = reconDetailed.StatementLines.First();

        // 4. Match
        var matchedRecon = await cashBankService.MatchTransactionAsync(new MatchTransactionRequest
        {
            BankReconciliationId = recon.Id,
            StatementLineId = stmtLine.Id,
            CashBankTransactionId = erpTx.Id,
            Notes = "Matched perfectly"
        }, _userId);

        var matchedLine = matchedRecon.StatementLines.First(l => l.Id == stmtLine.Id);
        Assert.True(matchedLine.IsMatched);

        var txAfterMatch = await context.CashBankTransactions.FindAsync(erpTx.Id);
        Assert.NotNull(txAfterMatch);
        Assert.True(txAfterMatch.IsReconciled);

        // 5. Unmatch
        var unmatchedRecon = await cashBankService.UnmatchTransactionAsync(recon.Id, stmtLine.Id, _userId);
        var lineAfterUnmatch = unmatchedRecon.StatementLines.First(l => l.Id == stmtLine.Id);
        Assert.False(lineAfterUnmatch.IsMatched);

        var txAfterUnmatch = await context.CashBankTransactions.FindAsync(erpTx.Id);
        Assert.NotNull(txAfterUnmatch);
        Assert.False(txAfterUnmatch.IsReconciled);
    }

    [Fact]
    public async Task BankReconciliation_Complete_EnforcesZeroDifferenceOrExplanation()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var bankAcc = (await cashBankService.GetAccountsAsync(_companyAId))
            .First(a => a.AccountType == CashBankAccountType.Bank);

        var recon = await cashBankService.StartBankReconciliationAsync(new StartBankReconciliationRequest
        {
            CashBankAccountId = bankAcc.Id,
            StatementStartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            StatementEndDate = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc),
            StatementOpeningBalance = 0m,
            StatementClosingBalance = 1500m
        }, _userId);

        // Unexplained discrepancy -> should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cashBankService.CompleteBankReconciliationAsync(recon.Id, new CompleteBankReconciliationRequest
            {
                OutstandingExplanationNotes = "" // Empty explanation
            }, _userId));

        // With documented explanation -> should succeed
        var finalized = await cashBankService.CompleteBankReconciliationAsync(recon.Id, new CompleteBankReconciliationRequest
        {
            OutstandingExplanationNotes = "Customer cheque deposited on Nov 30 cleared in bank on Dec 01"
        }, _userId);

        Assert.Equal(BankReconciliationStatus.Reconciled, finalized.Status);
        Assert.NotNull(finalized.CompletedAt);
    }

    [Fact]
    public async Task ReconciliationService_AuditsCashBankBalancesAndReconciliation()
    {
        using var context = CreateDbContext();
        var glService = new GeneralLedgerService(context, _tenantService);
        var cashBankService = new CashBankService(context, _tenantService, glService);
        var reconService = new ReconciliationService(context, _tenantService);

        await glService.EnsureDefaultChartOfAccountsAsync(_companyAId);
        await cashBankService.EnsureDefaultAccountsAsync(_companyAId);

        var run = await reconService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            Scope = ReconciliationScope.BankReconciliation
        }, _userId);

        Assert.NotNull(run);
        Assert.True(run.TotalChecks > 0);
        Assert.Equal(0, run.FailedChecks);
    }
}
