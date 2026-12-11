using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class CashBankService : ICashBankService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IGeneralLedgerService _glService;

    public CashBankService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        IGeneralLedgerService glService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
        _glService = glService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId 
            ?? throw new UnauthorizedAccessException("Tenant context is required for banking operations.");
    }

    private static string MaskAccountNumber(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var clean = raw.Trim();
        if (clean.Length <= 4) return clean;
        return "XXXX-XXXX-" + clean[^4..];
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    // ==========================================
    // ACCOUNT CONFIGURATION
    // ==========================================

    public async Task<List<CashBankAccountDto>> GetAccountsAsync(
        Guid companyId,
        Guid? branchId = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CashBankAccounts
            .Include(a => a.Company)
            .Include(a => a.Branch)
            .Include(a => a.LinkedGeneralLedgerAccount)
            .Where(a => a.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(a => a.BranchId == branchId.Value || a.BranchId == null);

        if (!includeInactive)
            query = query.Where(a => a.IsActive);

        var list = await query
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        return list.Select(MapAccountDto).ToList();
    }

    public async Task<CashBankAccountDto> GetAccountByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var acc = await _context.CashBankAccounts
            .Include(a => a.Company)
            .Include(a => a.Branch)
            .Include(a => a.LinkedGeneralLedgerAccount)
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Cash/Bank account {accountId} not found.");

        return MapAccountDto(acc);
    }

    public async Task<CashBankAccountDto> CreateAccountAsync(
        CreateCashBankAccountRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var exists = await _context.CashBankAccounts
            .AnyAsync(a => a.CompanyId == request.CompanyId && a.AccountCode == request.AccountCode, cancellationToken);
        if (exists)
            throw new InvalidOperationException($"Account code '{request.AccountCode}' already exists for this company.");

        Guid glAccountId;
        if (request.LinkedGeneralLedgerAccountId.HasValue && request.LinkedGeneralLedgerAccountId.Value != Guid.Empty)
        {
            var glAcc = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == request.LinkedGeneralLedgerAccountId.Value && a.CompanyId == request.CompanyId, cancellationToken)
                ?? throw new KeyNotFoundException($"Linked General Ledger account not found in this company.");
            glAccountId = glAcc.Id;
        }
        else
        {
            // Default to system Cash or Bank GL Account
            var targetRole = request.AccountType == CashBankAccountType.Cash 
                ? SystemAccountRole.CashInHand 
                : SystemAccountRole.Bank;

            var defaultGl = await _context.Accounts
                .FirstOrDefaultAsync(a => a.CompanyId == request.CompanyId && a.SystemRole == targetRole, cancellationToken);

            if (defaultGl == null)
            {
                await _glService.EnsureDefaultChartOfAccountsAsync(request.CompanyId, cancellationToken);
                defaultGl = await _context.Accounts
                    .FirstOrDefaultAsync(a => a.CompanyId == request.CompanyId && a.SystemRole == targetRole, cancellationToken)
                    ?? throw new InvalidOperationException($"Default GL account for {targetRole} could not be resolved.");
            }
            glAccountId = defaultGl.Id;
        }

        var entity = new CashBankAccount
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            AccountCode = request.AccountCode.Trim().ToUpperInvariant(),
            AccountName = request.AccountName.Trim(),
            AccountType = request.AccountType,
            BankName = request.BankName?.Trim(),
            AccountNumberMasked = MaskAccountNumber(request.AccountNumber),
            IFSC = request.IFSC?.Trim().ToUpperInvariant(),
            BranchName = request.BankBranchName?.Trim(),
            LinkedGeneralLedgerAccountId = glAccountId,
            OpeningBalance = request.OpeningBalance,
            OpeningBalanceDate = request.OpeningBalanceDate,
            CurrentBalance = request.OpeningBalance,
            IsActive = true,
            IsDefault = request.IsDefault
        };

        if (request.IsDefault)
        {
            var existingDefaults = await _context.CashBankAccounts
                .Where(a => a.CompanyId == request.CompanyId && a.AccountType == request.AccountType && a.IsDefault)
                .ToListAsync(cancellationToken);
            foreach (var ed in existingDefaults)
                ed.IsDefault = false;
        }

        await _context.CashBankAccounts.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetAccountByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<CashBankAccountDto> UpdateAccountAsync(
        Guid accountId,
        UpdateCashBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var acc = await _context.CashBankAccounts
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Cash/Bank account {accountId} not found.");

        acc.AccountName = request.AccountName.Trim();
        acc.BankName = request.BankName?.Trim();
        acc.IFSC = request.IFSC?.Trim().ToUpperInvariant();
        acc.BranchName = request.BankBranchName?.Trim();
        acc.IsActive = request.IsActive;

        if (request.IsDefault && !acc.IsDefault)
        {
            var others = await _context.CashBankAccounts
                .Where(a => a.CompanyId == acc.CompanyId && a.AccountType == acc.AccountType && a.Id != acc.Id && a.IsDefault)
                .ToListAsync(cancellationToken);
            foreach (var o in others)
                o.IsDefault = false;
            acc.IsDefault = true;
        }
        else if (!request.IsDefault)
        {
            acc.IsDefault = false;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await GetAccountByIdAsync(acc.Id, cancellationToken);
    }

    public async Task<int> EnsureDefaultAccountsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        await _glService.EnsureDefaultChartOfAccountsAsync(companyId, cancellationToken);

        var cashGl = await _context.Accounts
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.SystemRole == SystemAccountRole.CashInHand, cancellationToken)
            ?? throw new InvalidOperationException("Cash GL account missing.");

        var bankGl = await _context.Accounts
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.SystemRole == SystemAccountRole.Bank, cancellationToken)
            ?? throw new InvalidOperationException("Bank GL account missing.");

        var branches = await _context.Branches
            .Where(b => b.CompanyId == companyId && b.IsActive)
            .ToListAsync(cancellationToken);

        int created = 0;

        // 1. Branch Cash Accounts
        foreach (var branch in branches)
        {
            var code = $"CASH-{branch.BranchCode}";
            var exists = await _context.CashBankAccounts
                .AnyAsync(a => a.CompanyId == companyId && a.AccountCode == code, cancellationToken);

            if (!exists)
            {
                _context.CashBankAccounts.Add(new CashBankAccount
                {
                    TenantId = tenantId,
                    CompanyId = companyId,
                    BranchId = branch.Id,
                    AccountCode = code,
                    AccountName = $"{branch.Name} Main Cash Drawer",
                    AccountType = CashBankAccountType.Cash,
                    LinkedGeneralLedgerAccountId = cashGl.Id,
                    OpeningBalance = 0m,
                    OpeningBalanceDate = new DateTime(DateTime.UtcNow.Year, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                    CurrentBalance = 0m,
                    IsActive = true,
                    IsDefault = branch.IsMainBranch
                });
                created++;
            }
        }

        // 2. Company Primary Bank Account
        bool isTharun = company.LegalName.Contains("Tharun", StringComparison.OrdinalIgnoreCase) ||
                        company.TradeName.Contains("Tharun", StringComparison.OrdinalIgnoreCase);

        var bankCode = isTharun ? "BANK-IB-01" : "BANK-SBI-01";
        var bankName = isTharun ? "Indian Bank" : "State Bank of India";
        var ifsc = isTharun ? "IDIB000S123" : "SBIN0001234";
        var branchNameStr = isTharun ? "Sankarankovil Main" : "Madurai Main";

        var bankExists = await _context.CashBankAccounts
            .AnyAsync(a => a.CompanyId == companyId && a.AccountCode == bankCode, cancellationToken);

        if (!bankExists)
        {
            _context.CashBankAccounts.Add(new CashBankAccount
            {
                TenantId = tenantId,
                CompanyId = companyId,
                BranchId = null, // Company-wide bank account
                AccountCode = bankCode,
                AccountName = $"{company.TradeName} - {bankName} Current A/C",
                AccountType = CashBankAccountType.Bank,
                BankName = bankName,
                AccountNumberMasked = "XXXX-XXXX-7565",
                IFSC = ifsc,
                BranchName = branchNameStr,
                LinkedGeneralLedgerAccountId = bankGl.Id,
                OpeningBalance = 0m,
                OpeningBalanceDate = new DateTime(DateTime.UtcNow.Year, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                CurrentBalance = 0m,
                IsActive = true,
                IsDefault = true
            });
            created++;
        }

        // 3. Company UPI Settlement Account
        var upiCode = isTharun ? "UPI-TSTP-01" : "UPI-UT-01";
        var upiExists = await _context.CashBankAccounts
            .AnyAsync(a => a.CompanyId == companyId && a.AccountCode == upiCode, cancellationToken);

        if (!upiExists)
        {
            _context.CashBankAccounts.Add(new CashBankAccount
            {
                TenantId = tenantId,
                CompanyId = companyId,
                BranchId = null,
                AccountCode = upiCode,
                AccountName = $"{company.TradeName} - UPI / QR Collection Virtual A/C",
                AccountType = CashBankAccountType.UPI,
                BankName = bankName,
                AccountNumberMasked = "UPI-VPA-MERCHANT",
                IFSC = ifsc,
                LinkedGeneralLedgerAccountId = bankGl.Id,
                OpeningBalance = 0m,
                OpeningBalanceDate = new DateTime(DateTime.UtcNow.Year, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                CurrentBalance = 0m,
                IsActive = true,
                IsDefault = false
            });
            created++;
        }

        if (created > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return await _context.CashBankAccounts.CountAsync(a => a.CompanyId == companyId, cancellationToken);
    }

    // ==========================================
    // TRANSACTION LEDGER & ADJUSTMENTS
    // ==========================================

    public async Task<List<CashBankTransactionDto>> GetTransactionsAsync(
        Guid accountId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CashBankTransactions
            .Include(t => t.Company)
            .Include(t => t.Branch)
            .Include(t => t.CashBankAccount)
            .Include(t => t.JournalEntry)
            .Where(t => t.CashBankAccountId == accountId);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransactionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransactionDate <= toDate.Value);

        var list = await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapTransactionDto).ToList();
    }

    public async Task<CashBankTransactionDto> CreateBankAdjustmentAsync(
        CreateBankAdjustmentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var account = await _context.CashBankAccounts
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == request.CashBankAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Account {request.CashBankAccountId} not found.");

        var companyId = account.CompanyId;

        decimal debit = 0m;
        decimal credit = 0m;

        if (request.TransactionType == CashBankTransactionType.BankCharge || request.TransactionType == CashBankTransactionType.Payment)
        {
            credit = request.Amount; // Funds out
        }
        else if (request.TransactionType == CashBankTransactionType.Interest || request.TransactionType == CashBankTransactionType.Receipt)
        {
            debit = request.Amount; // Funds in
        }
        else
        {
            // Generic Adjustment: positive = in (debit), negative = out (credit)
            if (request.Amount >= 0) debit = request.Amount;
            else credit = Math.Abs(request.Amount);
        }

        // Post balanced GL journal entry
        await _glService.EnsureDefaultChartOfAccountsAsync(companyId, cancellationToken);

        Guid expenseOrIncomeAccountId;
        if (credit > 0m)
        {
            // Bank charge or expense: debit expense, credit bank
            var expAcc = await _context.Accounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == AccountType.Expense, cancellationToken)
                ?? throw new InvalidOperationException("Expense account missing.");
            expenseOrIncomeAccountId = expAcc.Id;
        }
        else
        {
            // Interest or income: debit bank, credit income
            var incAcc = await _context.Accounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == AccountType.Income, cancellationToken)
                ?? throw new InvalidOperationException("Income account missing.");
            expenseOrIncomeAccountId = incAcc.Id;
        }

        var journalLines = new List<JournalLineRequest>();
        if (credit > 0m)
        {
            journalLines.Add(new JournalLineRequest { AccountId = expenseOrIncomeAccountId, DebitAmount = credit, CreditAmount = 0m, Description = request.Description });
            journalLines.Add(new JournalLineRequest { AccountId = account.LinkedGeneralLedgerAccountId, DebitAmount = 0m, CreditAmount = credit, Description = request.Description });
        }
        else
        {
            journalLines.Add(new JournalLineRequest { AccountId = account.LinkedGeneralLedgerAccountId, DebitAmount = debit, CreditAmount = 0m, Description = request.Description });
            journalLines.Add(new JournalLineRequest { AccountId = expenseOrIncomeAccountId, DebitAmount = 0m, CreditAmount = debit, Description = request.Description });
        }

        var journal = await _glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = companyId,
            BranchId = account.BranchId,
            JournalDate = request.TransactionDate,
            Description = $"Bank Adjustment: {request.Description} - {account.AccountName}",
            PostImmediately = true,
            Lines = journalLines
        }, userId, cancellationToken);

        account.CurrentBalance += (debit - credit);

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = account.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = request.TransactionType,
            TransactionDate = request.TransactionDate,
            ReferenceNumber = request.ReferenceNumber,
            DebitAmount = debit,
            CreditAmount = credit,
            RunningBalance = account.CurrentBalance,
            Description = request.Description,
            SourceDocumentType = nameof(BankReconciliation),
            JournalEntryId = journal.Id,
            CreatedByUserId = userId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    // ==========================================
    // OPERATIONAL MODULE INTEGRATIONS
    // ==========================================

    public async Task<CashBankTransactionDto?> RecordSalePaymentAsync(
        Sale sale,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        if (sale.CompanyId == null || sale.CompanyId.Value == Guid.Empty || sale.PaidAmount <= 0m)
            return null;

        var tenantId = RequireTenantId();
        var companyId = sale.CompanyId.Value;

        // Check if already recorded
        var existing = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == nameof(Sale) && t.SourceDocumentId == sale.Id, cancellationToken);
        if (existing != null) return MapTransactionDto(existing);

        // Find appropriate account
        CashBankAccount? account = null;
        if (sale.PrimaryPaymentMethod == PaymentMethodType.Cash)
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.BranchId == sale.BranchId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken);
        }
        else
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsDefault && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);
        }

        if (account == null)
        {
            await EnsureDefaultAccountsAsync(companyId, cancellationToken);
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.IsActive, cancellationToken);
        }

        if (account == null) return null;

        account.CurrentBalance += sale.PaidAmount;

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = sale.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = CashBankTransactionType.Receipt,
            TransactionDate = sale.InvoiceDate,
            ReferenceNumber = sale.InvoiceNumber,
            DebitAmount = sale.PaidAmount, // Funds IN
            CreditAmount = 0m,
            RunningBalance = account.CurrentBalance,
            Description = $"POS Sale Payment - {sale.InvoiceNumber} ({sale.CustomerName})",
            SourceDocumentType = nameof(Sale),
            SourceDocumentId = sale.Id,
            SourceDocumentNumber = sale.InvoiceNumber,
            CreatedByUserId = userId ?? sale.UserId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    public async Task<CashBankTransactionDto?> RecordCustomerPaymentAsync(
        CustomerPayment payment,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var companyId = payment.CompanyId;

        // Prevent duplicate
        var existing = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == nameof(CustomerPayment) && t.SourceDocumentId == payment.Id, cancellationToken);
        if (existing != null) return MapTransactionDto(existing);

        CashBankAccount? account;
        if (payment.PaymentMethod == PaymentMethodType.Cash)
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.BranchId == payment.BranchId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken);
        }
        else
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsDefault && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);
        }

        if (account == null)
        {
            await EnsureDefaultAccountsAsync(companyId, cancellationToken);
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.IsActive, cancellationToken);
        }

        if (account == null) return null;

        account.CurrentBalance += payment.Amount;

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = CashBankTransactionType.Receipt,
            TransactionDate = payment.PaymentDate,
            ReferenceNumber = payment.ReferenceNumber ?? payment.PaymentNumber,
            DebitAmount = payment.Amount, // Funds IN
            CreditAmount = 0m,
            RunningBalance = account.CurrentBalance,
            Description = $"Customer Receipt {payment.PaymentNumber} - Ref {payment.ReferenceNumber}",
            SourceDocumentType = nameof(CustomerPayment),
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            CreatedByUserId = userId ?? payment.ReceivedByUserId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    public async Task<CashBankTransactionDto?> RecordCustomerPaymentReversalAsync(
        CustomerPayment payment,
        string reason,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var companyId = payment.CompanyId;

        // Check if already reversed
        var existing = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == $"{nameof(CustomerPayment)}_Reversal" && t.SourceDocumentId == payment.Id, cancellationToken);
        if (existing != null) return MapTransactionDto(existing);

        // Find initial receipt transaction to target same account
        var origTx = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == nameof(CustomerPayment) && t.SourceDocumentId == payment.Id, cancellationToken);

        CashBankAccount? account = null;
        if (origTx != null)
        {
            account = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == origTx.CashBankAccountId, cancellationToken);
        }

        if (account == null)
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);
        }

        if (account == null) return null;

        account.CurrentBalance -= payment.Amount;

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = CashBankTransactionType.Reversal,
            TransactionDate = DateTime.UtcNow,
            ReferenceNumber = $"REV-{payment.PaymentNumber}",
            DebitAmount = 0m,
            CreditAmount = payment.Amount, // Funds OUT (Inverting initial deposit)
            RunningBalance = account.CurrentBalance,
            Description = $"Customer Receipt Reversal - {payment.PaymentNumber}: {reason}",
            SourceDocumentType = $"{nameof(CustomerPayment)}_Reversal",
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            CreatedByUserId = userId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    public async Task<CashBankTransactionDto?> RecordSupplierPaymentAsync(
        SupplierPayment payment,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var companyId = payment.CompanyId;

        // Prevent duplicate
        var existing = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == nameof(SupplierPayment) && t.SourceDocumentId == payment.Id, cancellationToken);
        if (existing != null) return MapTransactionDto(existing);

        CashBankAccount? account;
        if (payment.PaymentMethod == SupplierPaymentMethod.Cash)
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.BranchId == payment.BranchId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken);
        }
        else
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsDefault && a.IsActive, cancellationToken)
                ?? await _context.CashBankAccounts
                    .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);
        }

        if (account == null)
        {
            await EnsureDefaultAccountsAsync(companyId, cancellationToken);
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.IsActive, cancellationToken);
        }

        if (account == null) return null;

        account.CurrentBalance -= payment.Amount;

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = CashBankTransactionType.Payment,
            TransactionDate = payment.PaymentDate,
            ReferenceNumber = payment.ReferenceNumber ?? payment.PaymentNumber,
            DebitAmount = 0m,
            CreditAmount = payment.Amount, // Funds OUT
            RunningBalance = account.CurrentBalance,
            Description = $"Supplier Payment Voucher {payment.PaymentNumber} - Ref {payment.ReferenceNumber}",
            SourceDocumentType = nameof(SupplierPayment),
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            CreatedByUserId = userId ?? payment.CreatedByUserId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    public async Task<CashBankTransactionDto?> RecordSupplierPaymentReversalAsync(
        SupplierPayment payment,
        string reason,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var companyId = payment.CompanyId;

        // Prevent duplicate reversal
        var existing = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == $"{nameof(SupplierPayment)}_Reversal" && t.SourceDocumentId == payment.Id, cancellationToken);
        if (existing != null) return MapTransactionDto(existing);

        var origTx = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.SourceDocumentType == nameof(SupplierPayment) && t.SourceDocumentId == payment.Id, cancellationToken);

        CashBankAccount? account = null;
        if (origTx != null)
        {
            account = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == origTx.CashBankAccountId, cancellationToken);
        }

        if (account == null)
        {
            account = await _context.CashBankAccounts
                .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);
        }

        if (account == null) return null;

        account.CurrentBalance += payment.Amount;

        var tx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            CashBankAccountId = account.Id,
            TransactionType = CashBankTransactionType.Reversal,
            TransactionDate = DateTime.UtcNow,
            ReferenceNumber = $"REV-{payment.PaymentNumber}",
            DebitAmount = payment.Amount, // Funds IN (Inverting initial withdrawal)
            CreditAmount = 0m,
            RunningBalance = account.CurrentBalance,
            Description = $"Supplier Payment Reversal - {payment.PaymentNumber}: {reason}",
            SourceDocumentType = $"{nameof(SupplierPayment)}_Reversal",
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            CreatedByUserId = userId
        };

        await _context.CashBankTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapTransactionDto(tx);
    }

    // ==========================================
    // INTERNAL TRANSFERS
    // ==========================================

    public async Task<InternalTransferDto> CreateInternalTransferAsync(
        CreateInternalTransferRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0m)
            throw new InvalidOperationException("Transfer amount must be strictly greater than zero.");

        if (request.SourceAccountId == request.DestinationAccountId)
            throw new InvalidOperationException("Source account and destination account cannot be identical.");

        var sourceAcc = await _context.CashBankAccounts
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == request.SourceAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Source account {request.SourceAccountId} not found.");

        var destAcc = await _context.CashBankAccounts
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == request.DestinationAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Destination account {request.DestinationAccountId} not found.");

        // Invariant: Company isolation
        if (sourceAcc.CompanyId != request.CompanyId || destAcc.CompanyId != request.CompanyId)
            throw new InvalidOperationException("Internal transfers must be strictly within the same legal company. Cross-company transfers are not permitted.");

        var year = request.TransferDate.Year;
        var count = await _context.InternalTransfers
            .CountAsync(t => t.CompanyId == request.CompanyId && t.TransferDate.Year == year, cancellationToken);

        var prefix = sourceAcc.Company?.TradeName.Contains("Tharun", StringComparison.OrdinalIgnoreCase) == true ? "TRF-TSTP" : "TRF-UT";
        var transferNumber = $"{prefix}-{year}-{(count + 1):D4}";

        // Post balanced General Ledger Journal Entry (Contra)
        var journal = await _glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = request.CompanyId,
            BranchId = sourceAcc.BranchId ?? destAcc.BranchId,
            JournalDate = request.TransferDate,
            Description = $"Internal Transfer {transferNumber} from {sourceAcc.AccountName} to {destAcc.AccountName}",
            Notes = request.Notes,
            PostImmediately = true,
            Lines = new List<JournalLineRequest>
            {
                new() // DEBIT Destination (Bank or Cash received)
                {
                    AccountId = destAcc.LinkedGeneralLedgerAccountId,
                    DebitAmount = request.Amount,
                    CreditAmount = 0m,
                    Description = $"Transfer received into {destAcc.AccountName}",
                    BranchId = destAcc.BranchId
                },
                new() // CREDIT Source (Bank or Cash paid)
                {
                    AccountId = sourceAcc.LinkedGeneralLedgerAccountId,
                    DebitAmount = 0m,
                    CreditAmount = request.Amount,
                    Description = $"Transfer withdrawn from {sourceAcc.AccountName}",
                    BranchId = sourceAcc.BranchId
                }
            }
        }, userId, cancellationToken);

        // Update balances and ledger
        sourceAcc.CurrentBalance -= request.Amount;
        destAcc.CurrentBalance += request.Amount;

        var sourceTx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = sourceAcc.BranchId,
            CashBankAccountId = sourceAcc.Id,
            TransactionType = CashBankTransactionType.InternalTransfer,
            TransactionDate = request.TransferDate,
            ReferenceNumber = request.ReferenceNumber ?? transferNumber,
            DebitAmount = 0m,
            CreditAmount = request.Amount, // Funds out
            RunningBalance = sourceAcc.CurrentBalance,
            Description = $"Transfer to {destAcc.AccountName} ({transferNumber})",
            SourceDocumentType = nameof(InternalTransfer),
            SourceDocumentNumber = transferNumber,
            JournalEntryId = journal.Id,
            CreatedByUserId = userId
        };

        var destTx = new CashBankTransaction
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = destAcc.BranchId,
            CashBankAccountId = destAcc.Id,
            TransactionType = CashBankTransactionType.InternalTransfer,
            TransactionDate = request.TransferDate,
            ReferenceNumber = request.ReferenceNumber ?? transferNumber,
            DebitAmount = request.Amount, // Funds in
            CreditAmount = 0m,
            RunningBalance = destAcc.CurrentBalance,
            Description = $"Transfer from {sourceAcc.AccountName} ({transferNumber})",
            SourceDocumentType = nameof(InternalTransfer),
            SourceDocumentNumber = transferNumber,
            JournalEntryId = journal.Id,
            CreatedByUserId = userId
        };

        await _context.CashBankTransactions.AddRangeAsync(new[] { sourceTx, destTx }, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var transfer = new InternalTransfer
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            TransferNumber = transferNumber,
            SourceAccountId = sourceAcc.Id,
            DestinationAccountId = destAcc.Id,
            TransferDate = request.TransferDate,
            Amount = request.Amount,
            ReferenceNumber = request.ReferenceNumber,
            Notes = request.Notes,
            Status = InternalTransferStatus.Completed,
            SourceTransactionId = sourceTx.Id,
            DestinationTransactionId = destTx.Id,
            JournalEntryId = journal.Id,
            CreatedByUserId = userId
        };

        sourceTx.SourceDocumentId = transfer.Id;
        destTx.SourceDocumentId = transfer.Id;

        await _context.InternalTransfers.AddAsync(transfer, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetInternalTransferByIdAsync(transfer.Id, cancellationToken);
    }

    public async Task<List<InternalTransferDto>> GetInternalTransfersAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.InternalTransfers
            .Include(t => t.Company)
            .Include(t => t.SourceAccount)
            .Include(t => t.DestinationAccount)
            .Include(t => t.JournalEntry)
            .Where(t => t.CompanyId == companyId);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransferDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransferDate <= toDate.Value);

        var list = await query
            .OrderByDescending(t => t.TransferDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapInternalTransferDto).ToList();
    }

    public async Task<InternalTransferDto> CancelInternalTransferAsync(
        Guid transferId,
        string reason,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.InternalTransfers
            .Include(t => t.SourceAccount)
            .Include(t => t.DestinationAccount)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Transfer {transferId} not found.");

        if (transfer.Status == InternalTransferStatus.Cancelled)
            throw new InvalidOperationException("Transfer is already cancelled.");

        if (transfer.JournalEntryId.HasValue)
        {
            await _glService.ReverseJournalEntryAsync(transfer.JournalEntryId.Value, $"Transfer cancellation: {reason}", userId, cancellationToken);
        }

        // Invert balances
        if (transfer.SourceAccount != null) transfer.SourceAccount.CurrentBalance += transfer.Amount;
        if (transfer.DestinationAccount != null) transfer.DestinationAccount.CurrentBalance -= transfer.Amount;

        transfer.Status = InternalTransferStatus.Cancelled;
        transfer.Notes = string.IsNullOrWhiteSpace(transfer.Notes) ? $"Cancelled: {reason}" : $"{transfer.Notes} | Cancelled: {reason}";

        await _context.SaveChangesAsync(cancellationToken);
        return await GetInternalTransferByIdAsync(transfer.Id, cancellationToken);
    }

    private async Task<InternalTransferDto> GetInternalTransferByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var t = await _context.InternalTransfers
            .Include(x => x.Company)
            .Include(x => x.SourceAccount)
            .Include(x => x.DestinationAccount)
            .Include(x => x.JournalEntry)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Transfer {id} not found.");

        return MapInternalTransferDto(t);
    }

    // ==========================================
    // BANK STATEMENT CSV IMPORT
    // ==========================================

    public async Task<BankStatementImportResultDto> ImportBankStatementCsvAsync(
        BankStatementImportRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var account = await _context.CashBankAccounts
            .FirstOrDefaultAsync(a => a.Id == request.CashBankAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Account {request.CashBankAccountId} not found.");

        if (string.IsNullOrWhiteSpace(request.CsvContent))
            throw new InvalidOperationException("CSV content is empty.");

        var result = new BankStatementImportResultDto
        {
            CashBankAccountId = account.Id
        };

        using var reader = new StringReader(request.CsvContent);
        string? line;
        bool isFirstLine = true;
        int lineNumber = 0;

        var statementLinesToAdd = new List<BankStatementLine>();

        while ((line = reader.ReadLine()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (isFirstLine && request.HasHeader)
            {
                isFirstLine = false;
                continue;
            }
            isFirstLine = false;

            result.TotalLinesRead++;

            var tokens = line.Split(',');
            if (tokens.Length <= Math.Max(request.DateColumnIndex, Math.Max(request.DebitColumnIndex, request.CreditColumnIndex)))
            {
                result.Warnings.Add($"Line {lineNumber}: Insufficient columns, skipped.");
                continue;
            }

            // Parse Date
            var dateStr = tokens[request.DateColumnIndex].Trim().Trim('"');
            if (!DateTime.TryParseExact(dateStr, request.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var txDate) &&
                !DateTime.TryParse(dateStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out txDate))
            {
                result.Warnings.Add($"Line {lineNumber}: Unrecognized date '{dateStr}', skipped.");
                continue;
            }

            var desc = request.DescriptionColumnIndex < tokens.Length ? tokens[request.DescriptionColumnIndex].Trim().Trim('"') : "Bank Transaction";
            var refNo = request.ReferenceColumnIndex < tokens.Length ? tokens[request.ReferenceColumnIndex].Trim().Trim('"') : string.Empty;

            decimal debit = 0m;
            decimal credit = 0m;
            decimal balance = 0m;

            if (request.DebitColumnIndex < tokens.Length)
            {
                var dStr = tokens[request.DebitColumnIndex].Trim().Trim('"');
                decimal.TryParse(dStr, NumberStyles.Any, CultureInfo.InvariantCulture, out debit);
            }

            if (request.CreditColumnIndex < tokens.Length)
            {
                var cStr = tokens[request.CreditColumnIndex].Trim().Trim('"');
                decimal.TryParse(cStr, NumberStyles.Any, CultureInfo.InvariantCulture, out credit);
            }

            if (request.BalanceColumnIndex < tokens.Length)
            {
                var bStr = tokens[request.BalanceColumnIndex].Trim().Trim('"');
                decimal.TryParse(bStr, NumberStyles.Any, CultureInfo.InvariantCulture, out balance);
            }

            // Deduplication Hash
            var hashInput = $"{account.Id}_{txDate:yyyyMMdd}_{refNo}_{debit:F2}_{credit:F2}_{balance:F2}";
            var importHash = ComputeHash(hashInput);

            var alreadyImported = await _context.BankStatementLines
                .AnyAsync(sl => sl.CashBankAccountId == account.Id && sl.ImportHash == importHash, cancellationToken);

            if (alreadyImported || statementLinesToAdd.Any(sl => sl.ImportHash == importHash))
            {
                result.DuplicatesSkipped++;
                continue;
            }

            var statementLine = new BankStatementLine
            {
                TenantId = tenantId,
                BankReconciliationId = request.BankReconciliationId ?? Guid.Empty,
                CashBankAccountId = account.Id,
                TransactionDate = DateTime.SpecifyKind(txDate, DateTimeKind.Utc),
                Description = desc,
                ReferenceNumber = string.IsNullOrWhiteSpace(refNo) ? null : refNo,
                DebitAmount = debit,
                CreditAmount = credit,
                BalanceAfter = balance,
                IsMatched = false,
                ImportHash = importHash
            };

            statementLinesToAdd.Add(statementLine);
            result.SuccessfullyImported++;
            result.TotalDebits += debit;
            result.TotalCredits += credit;
        }

        if (statementLinesToAdd.Count > 0)
        {
            await _context.BankStatementLines.AddRangeAsync(statementLinesToAdd, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            result.ImportedLines = statementLinesToAdd.Select(MapStatementLineDto).ToList();
        }

        return result;
    }

    // ==========================================
    // BANK RECONCILIATION WORKFLOW
    // ==========================================

    public async Task<BankReconciliationDto> StartBankReconciliationAsync(
        StartBankReconciliationRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var account = await _context.CashBankAccounts
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == request.CashBankAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Account {request.CashBankAccountId} not found.");

        var year = request.StatementEndDate.Year;
        var count = await _context.BankReconciliations
            .CountAsync(r => r.CompanyId == account.CompanyId && r.StatementEndDate.Year == year, cancellationToken);

        var prefix = account.Company?.TradeName.Contains("Tharun", StringComparison.OrdinalIgnoreCase) == true ? "BR-TSTP" : "BR-UT";
        var reconNumber = $"{prefix}-{year}-{(count + 1):D4}";

        var bookBalance = account.CurrentBalance;
        var diff = request.StatementClosingBalance - bookBalance;

        var recon = new BankReconciliation
        {
            TenantId = tenantId,
            CompanyId = account.CompanyId,
            CashBankAccountId = account.Id,
            ReconciliationNumber = reconNumber,
            StatementStartDate = request.StatementStartDate,
            StatementEndDate = request.StatementEndDate,
            StatementOpeningBalance = request.StatementOpeningBalance,
            StatementClosingBalance = request.StatementClosingBalance,
            BookBalance = bookBalance,
            MatchedAmount = 0m,
            UnmatchedStatementAmount = request.StatementClosingBalance - request.StatementOpeningBalance,
            UnmatchedBookAmount = bookBalance,
            ReconciliationDifference = diff,
            Status = BankReconciliationStatus.Draft,
            Notes = request.Notes
        };

        await _context.BankReconciliations.AddAsync(recon, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // Attach unassigned statement lines within date range
        var unassignedLines = await _context.BankStatementLines
            .Where(sl => sl.CashBankAccountId == account.Id && sl.BankReconciliationId == Guid.Empty &&
                         sl.TransactionDate >= request.StatementStartDate && sl.TransactionDate <= request.StatementEndDate)
            .ToListAsync(cancellationToken);

        foreach (var l in unassignedLines)
        {
            l.BankReconciliationId = recon.Id;
        }

        if (unassignedLines.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return await GetBankReconciliationByIdAsync(recon.Id, cancellationToken);
    }

    public async Task<List<BankReconciliationDto>> GetBankReconciliationsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var list = await _context.BankReconciliations
            .Include(r => r.Company)
            .Include(r => r.CashBankAccount)
            .Include(r => r.CompletedByUser)
            .Include(r => r.StatementLines)
            .Where(r => r.CashBankAccountId == accountId)
            .OrderByDescending(r => r.StatementEndDate)
            .ToListAsync(cancellationToken);

        return list.Select(r => MapReconciliationDto(r)).ToList();
    }

    public async Task<BankReconciliationDto> GetBankReconciliationByIdAsync(
        Guid reconciliationId,
        CancellationToken cancellationToken = default)
    {
        var recon = await _context.BankReconciliations
            .Include(r => r.Company)
            .Include(r => r.CashBankAccount)
            .Include(r => r.CompletedByUser)
            .Include(r => r.StatementLines)
            .FirstOrDefaultAsync(r => r.Id == reconciliationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Bank reconciliation {reconciliationId} not found.");

        // Unmatched ERP Book transactions for this account in the same range
        var unmatchedTx = await _context.CashBankTransactions
            .Where(t => t.CashBankAccountId == recon.CashBankAccountId && !t.IsReconciled &&
                        t.TransactionDate >= recon.StatementStartDate && t.TransactionDate <= recon.StatementEndDate)
            .OrderBy(t => t.TransactionDate)
            .ToListAsync(cancellationToken);

        var dto = MapReconciliationDto(recon);
        dto.UnmatchedBookTransactions = unmatchedTx.Select(MapTransactionDto).ToList();
        return dto;
    }

    public async Task<BankReconciliationDto> MatchTransactionAsync(
        MatchTransactionRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var recon = await _context.BankReconciliations
            .FirstOrDefaultAsync(r => r.Id == request.BankReconciliationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Bank reconciliation {request.BankReconciliationId} not found.");

        if (recon.Status == BankReconciliationStatus.Reconciled)
            throw new InvalidOperationException("Cannot match transactions on an already completed reconciliation.");

        var line = await _context.BankStatementLines
            .FirstOrDefaultAsync(l => l.Id == request.StatementLineId && l.BankReconciliationId == recon.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Statement line {request.StatementLineId} not found in this reconciliation.");

        if (line.IsMatched)
            throw new InvalidOperationException("Statement line is already matched.");

        var tx = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.Id == request.CashBankTransactionId && t.CashBankAccountId == recon.CashBankAccountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Cash/Bank transaction {request.CashBankTransactionId} not found for this account.");

        if (tx.IsReconciled)
            throw new InvalidOperationException("ERP transaction is already matched.");

        decimal stmtAmount = line.CreditAmount > 0 ? line.CreditAmount : line.DebitAmount;
        decimal erpAmount = tx.DebitAmount > 0 ? tx.DebitAmount : tx.CreditAmount;
        decimal diff = Math.Abs(stmtAmount - erpAmount);

        // Update statement line
        line.IsMatched = true;
        line.MatchedCashBankTransactionId = tx.Id;
        line.MatchedAt = DateTime.UtcNow;

        // Update ERP transaction
        tx.IsReconciled = true;
        tx.ReconciledAt = DateTime.UtcNow;
        tx.BankReconciliationId = recon.Id;

        // Create match audit
        var match = new BankTransactionMatch
        {
            TenantId = tenantId,
            BankReconciliationId = recon.Id,
            BankStatementLineId = line.Id,
            CashBankTransactionId = tx.Id,
            MatchedAmount = erpAmount,
            Difference = diff,
            Notes = request.Notes,
            MatchedByUserId = userId,
            MatchedAt = DateTime.UtcNow
        };

        await _context.BankTransactionMatches.AddAsync(match, cancellationToken);
        await RecalculateReconciliationTotalsAsync(recon, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return await GetBankReconciliationByIdAsync(recon.Id, cancellationToken);
    }

    public async Task<BankReconciliationDto> UnmatchTransactionAsync(
        Guid reconciliationId,
        Guid statementLineId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var recon = await _context.BankReconciliations
            .FirstOrDefaultAsync(r => r.Id == reconciliationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Bank reconciliation {reconciliationId} not found.");

        if (recon.Status == BankReconciliationStatus.Reconciled)
            throw new InvalidOperationException("Cannot modify an already completed reconciliation.");

        var line = await _context.BankStatementLines
            .FirstOrDefaultAsync(l => l.Id == statementLineId && l.BankReconciliationId == recon.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Statement line {statementLineId} not found.");

        if (!line.IsMatched || !line.MatchedCashBankTransactionId.HasValue)
            throw new InvalidOperationException("Statement line is not matched.");

        var tx = await _context.CashBankTransactions
            .FirstOrDefaultAsync(t => t.Id == line.MatchedCashBankTransactionId.Value, cancellationToken);

        if (tx != null)
        {
            tx.IsReconciled = false;
            tx.ReconciledAt = null;
            tx.BankReconciliationId = null;
        }

        var matches = await _context.BankTransactionMatches
            .Where(m => m.BankStatementLineId == line.Id)
            .ToListAsync(cancellationToken);
        _context.BankTransactionMatches.RemoveRange(matches);

        line.IsMatched = false;
        line.MatchedCashBankTransactionId = null;
        line.MatchedAt = null;

        await RecalculateReconciliationTotalsAsync(recon, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetBankReconciliationByIdAsync(recon.Id, cancellationToken);
    }

    public async Task<BankReconciliationDto> CompleteBankReconciliationAsync(
        Guid reconciliationId,
        CompleteBankReconciliationRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var recon = await _context.BankReconciliations
            .FirstOrDefaultAsync(r => r.Id == reconciliationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Bank reconciliation {reconciliationId} not found.");

        if (recon.Status == BankReconciliationStatus.Reconciled)
            throw new InvalidOperationException("Reconciliation is already finalized.");

        await RecalculateReconciliationTotalsAsync(recon, cancellationToken);

        // Verification invariant: Zero difference OR documented outstanding explanation
        if (Math.Abs(recon.ReconciliationDifference) > 0.01m && string.IsNullOrWhiteSpace(request.OutstandingExplanationNotes))
        {
            throw new InvalidOperationException(
                $"Cannot complete reconciliation with an unexplained difference of ₹{recon.ReconciliationDifference:N2}. " +
                "You must either match all items or provide an approved outstanding explanation note.");
        }

        recon.Status = BankReconciliationStatus.Reconciled;
        recon.CompletedAt = DateTime.UtcNow;
        recon.CompletedByUserId = userId;
        if (!string.IsNullOrWhiteSpace(request.OutstandingExplanationNotes))
        {
            recon.Notes = string.IsNullOrWhiteSpace(recon.Notes) 
                ? request.OutstandingExplanationNotes 
                : $"{recon.Notes} | Explanation: {request.OutstandingExplanationNotes}";
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await GetBankReconciliationByIdAsync(recon.Id, cancellationToken);
    }

    private async Task RecalculateReconciliationTotalsAsync(BankReconciliation recon, CancellationToken cancellationToken)
    {
        var lines = await _context.BankStatementLines
            .Where(l => l.BankReconciliationId == recon.Id)
            .ToListAsync(cancellationToken);

        var matchedLines = lines.Where(l => l.IsMatched).ToList();
        var unmatchedLines = lines.Where(l => !l.IsMatched).ToList();

        decimal matchedAmount = matchedLines.Sum(l => l.CreditAmount > 0 ? l.CreditAmount : l.DebitAmount);
        decimal unmatchedStmtAmount = unmatchedLines.Sum(l => l.CreditAmount - l.DebitAmount);

        var account = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == recon.CashBankAccountId, cancellationToken);
        var currentBook = account?.CurrentBalance ?? 0m;

        recon.BookBalance = currentBook;
        recon.MatchedAmount = matchedAmount;
        recon.UnmatchedStatementAmount = unmatchedStmtAmount;

        // Adjusted book balance = BookBalance + Unmatched Statement Items
        var adjustedBook = currentBook + unmatchedStmtAmount;
        recon.ReconciliationDifference = recon.StatementClosingBalance - adjustedBook;
    }

    // ==========================================
    // DTO MAPPERS
    // ==========================================

    private static CashBankAccountDto MapAccountDto(CashBankAccount a)
    {
        return new CashBankAccountDto
        {
            Id = a.Id,
            CompanyId = a.CompanyId,
            CompanyName = a.Company?.LegalName ?? string.Empty,
            BranchId = a.BranchId,
            BranchName = a.Branch?.Name,
            AccountCode = a.AccountCode,
            AccountName = a.AccountName,
            AccountType = a.AccountType,
            BankName = a.BankName,
            AccountNumberMasked = a.AccountNumberMasked,
            IFSC = a.IFSC,
            BankBranchName = a.BranchName,
            LinkedGeneralLedgerAccountId = a.LinkedGeneralLedgerAccountId,
            LinkedGeneralLedgerAccountCode = a.LinkedGeneralLedgerAccount?.AccountCode ?? string.Empty,
            LinkedGeneralLedgerAccountName = a.LinkedGeneralLedgerAccount?.AccountName ?? string.Empty,
            OpeningBalance = a.OpeningBalance,
            OpeningBalanceDate = a.OpeningBalanceDate,
            CurrentBalance = a.CurrentBalance,
            IsActive = a.IsActive,
            IsDefault = a.IsDefault,
            CreatedAt = a.CreatedAt
        };
    }

    private static CashBankTransactionDto MapTransactionDto(CashBankTransaction t)
    {
        return new CashBankTransactionDto
        {
            Id = t.Id,
            CompanyId = t.CompanyId,
            CompanyName = t.Company?.LegalName ?? string.Empty,
            BranchId = t.BranchId,
            BranchName = t.Branch?.Name,
            CashBankAccountId = t.CashBankAccountId,
            AccountCode = t.CashBankAccount?.AccountCode ?? string.Empty,
            AccountName = t.CashBankAccount?.AccountName ?? string.Empty,
            TransactionType = t.TransactionType,
            TransactionDate = t.TransactionDate,
            ReferenceNumber = t.ReferenceNumber,
            DebitAmount = t.DebitAmount,
            CreditAmount = t.CreditAmount,
            RunningBalance = t.RunningBalance,
            Description = t.Description,
            SourceDocumentType = t.SourceDocumentType,
            SourceDocumentId = t.SourceDocumentId,
            SourceDocumentNumber = t.SourceDocumentNumber,
            JournalEntryId = t.JournalEntryId,
            JournalNumber = t.JournalEntry?.JournalNumber,
            IsReconciled = t.IsReconciled,
            ReconciledAt = t.ReconciledAt,
            BankReconciliationId = t.BankReconciliationId,
            CreatedAt = t.CreatedAt
        };
    }

    private static InternalTransferDto MapInternalTransferDto(InternalTransfer tr)
    {
        return new InternalTransferDto
        {
            Id = tr.Id,
            CompanyId = tr.CompanyId,
            CompanyName = tr.Company?.LegalName ?? string.Empty,
            TransferNumber = tr.TransferNumber,
            SourceAccountId = tr.SourceAccountId,
            SourceAccountName = tr.SourceAccount?.AccountName ?? string.Empty,
            DestinationAccountId = tr.DestinationAccountId,
            DestinationAccountName = tr.DestinationAccount?.AccountName ?? string.Empty,
            TransferDate = tr.TransferDate,
            Amount = tr.Amount,
            ReferenceNumber = tr.ReferenceNumber,
            Notes = tr.Notes,
            Status = tr.Status,
            JournalEntryId = tr.JournalEntryId,
            JournalNumber = tr.JournalEntry?.JournalNumber,
            CreatedAt = tr.CreatedAt
        };
    }

    private static BankStatementLineDto MapStatementLineDto(BankStatementLine l)
    {
        return new BankStatementLineDto
        {
            Id = l.Id,
            BankReconciliationId = l.BankReconciliationId,
            CashBankAccountId = l.CashBankAccountId,
            TransactionDate = l.TransactionDate,
            ValueDate = l.ValueDate,
            Description = l.Description,
            ReferenceNumber = l.ReferenceNumber,
            DebitAmount = l.DebitAmount,
            CreditAmount = l.CreditAmount,
            BalanceAfter = l.BalanceAfter,
            IsMatched = l.IsMatched,
            MatchedCashBankTransactionId = l.MatchedCashBankTransactionId,
            MatchedAt = l.MatchedAt
        };
    }

    private static BankReconciliationDto MapReconciliationDto(BankReconciliation r)
    {
        return new BankReconciliationDto
        {
            Id = r.Id,
            CompanyId = r.CompanyId,
            CompanyName = r.Company?.LegalName ?? string.Empty,
            CashBankAccountId = r.CashBankAccountId,
            AccountName = r.CashBankAccount?.AccountName ?? string.Empty,
            AccountNumberMasked = r.CashBankAccount?.AccountNumberMasked ?? string.Empty,
            ReconciliationNumber = r.ReconciliationNumber,
            StatementStartDate = r.StatementStartDate,
            StatementEndDate = r.StatementEndDate,
            StatementOpeningBalance = r.StatementOpeningBalance,
            StatementClosingBalance = r.StatementClosingBalance,
            BookBalance = r.BookBalance,
            MatchedAmount = r.MatchedAmount,
            UnmatchedStatementAmount = r.UnmatchedStatementAmount,
            UnmatchedBookAmount = r.UnmatchedBookAmount,
            ReconciliationDifference = r.ReconciliationDifference,
            Status = r.Status,
            Notes = r.Notes,
            CompletedAt = r.CompletedAt,
            CompletedByUserName = r.CompletedByUser?.FullName ?? r.CompletedByUser?.Username,
            TotalStatementLines = r.StatementLines?.Count ?? 0,
            MatchedStatementLines = r.StatementLines?.Count(l => l.IsMatched) ?? 0,
            StatementLines = r.StatementLines?.Select(MapStatementLineDto).ToList() ?? new List<BankStatementLineDto>(),
            CreatedAt = r.CreatedAt
        };
    }
}
