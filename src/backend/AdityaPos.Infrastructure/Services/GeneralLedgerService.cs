using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class GeneralLedgerService : IGeneralLedgerService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    public GeneralLedgerService(AppDbContext context, ICurrentTenantService currentTenantService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required for accounting operations.");
    }

    // ==========================================
    // CHART OF ACCOUNTS OPERATIONS
    // ==========================================

    public async Task<ChartOfAccountsSummaryDto> GetChartOfAccountsAsync(
        Guid companyId,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        await EnsureDefaultChartOfAccountsAsync(companyId, cancellationToken);

        var query = _context.Accounts
            .Include(a => a.ParentAccount)
            .Include(a => a.SubAccounts)
            .Where(a => a.CompanyId == companyId);

        if (!includeInactive)
            query = query.Where(a => a.IsActive);

        var accounts = await query
            .OrderBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        // Pre-calculate balances from journal lines for posted entries
        var accountIds = accounts.Select(a => a.Id).ToList();
        var lines = await _context.JournalLines
            .Where(l => accountIds.Contains(l.AccountId) && l.JournalEntry!.Status == JournalStatus.Posted)
            .GroupBy(l => l.AccountId)
            .Select(g => new
            {
                AccountId = g.Key,
                TotalDebit = g.Sum(l => l.DebitAmount),
                TotalCredit = g.Sum(l => l.CreditAmount)
            })
            .ToListAsync(cancellationToken);

        var balanceMap = lines.ToDictionary(l => l.AccountId, l => (l.TotalDebit, l.TotalCredit));

        var dtos = accounts.Select(a =>
        {
            var (debit, credit) = balanceMap.TryGetValue(a.Id, out var val) ? val : (0m, 0m);
            var balance = (a.AccountNature == AccountNature.Debit)
                ? (debit - credit)
                : (credit - debit);

            return new AccountDto
            {
                Id = a.Id,
                CompanyId = a.CompanyId,
                CompanyName = company.TradeName ?? company.LegalName,
                AccountCode = a.AccountCode,
                AccountName = a.AccountName,
                AccountType = a.AccountType,
                AccountNature = a.AccountNature,
                ParentAccountId = a.ParentAccountId,
                ParentAccountName = a.ParentAccount?.AccountName,
                SystemRole = a.SystemRole,
                IsSystemAccount = a.IsSystemAccount,
                IsActive = a.IsActive,
                Description = a.Description,
                DebitTotal = debit,
                CreditTotal = credit,
                CurrentBalance = balance,
                SubAccountsCount = a.SubAccounts.Count,
                CreatedAt = a.CreatedAt
            };
        }).ToList();

        return new ChartOfAccountsSummaryDto
        {
            CompanyId = company.Id,
            CompanyName = company.TradeName ?? company.LegalName,
            TotalAccounts = dtos.Count,
            AssetCount = dtos.Count(a => a.AccountType == AccountType.Asset),
            LiabilityCount = dtos.Count(a => a.AccountType == AccountType.Liability),
            EquityCount = dtos.Count(a => a.AccountType == AccountType.Equity),
            IncomeCount = dtos.Count(a => a.AccountType == AccountType.Income),
            ExpenseCount = dtos.Count(a => a.AccountType == AccountType.Expense),
            Accounts = dtos
        };
    }

    public async Task<AccountDto> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var a = await _context.Accounts
            .Include(acc => acc.Company)
            .Include(acc => acc.ParentAccount)
            .Include(acc => acc.SubAccounts)
            .FirstOrDefaultAsync(acc => acc.Id == accountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Account {accountId} not found.");

        var totals = await _context.JournalLines
            .Where(l => l.AccountId == accountId && l.JournalEntry!.Status == JournalStatus.Posted)
            .GroupBy(l => l.AccountId)
            .Select(g => new { Debit = g.Sum(l => l.DebitAmount), Credit = g.Sum(l => l.CreditAmount) })
            .FirstOrDefaultAsync(cancellationToken);

        var debit = totals?.Debit ?? 0m;
        var credit = totals?.Credit ?? 0m;
        var balance = (a.AccountNature == AccountNature.Debit) ? (debit - credit) : (credit - debit);

        return new AccountDto
        {
            Id = a.Id,
            CompanyId = a.CompanyId,
            CompanyName = a.Company?.TradeName ?? a.Company?.LegalName,
            AccountCode = a.AccountCode,
            AccountName = a.AccountName,
            AccountType = a.AccountType,
            AccountNature = a.AccountNature,
            ParentAccountId = a.ParentAccountId,
            ParentAccountName = a.ParentAccount?.AccountName,
            SystemRole = a.SystemRole,
            IsSystemAccount = a.IsSystemAccount,
            IsActive = a.IsActive,
            Description = a.Description,
            DebitTotal = debit,
            CreditTotal = credit,
            CurrentBalance = balance,
            SubAccountsCount = a.SubAccounts.Count,
            CreatedAt = a.CreatedAt
        };
    }

    public async Task<AccountDto> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var existingCode = await _context.Accounts
            .AnyAsync(a => a.CompanyId == request.CompanyId && a.AccountCode == request.AccountCode.Trim(), cancellationToken);

        if (existingCode)
        {
            throw new InvalidOperationException($"Account code '{request.AccountCode}' already exists for company '{company.TradeName ?? company.LegalName}'.");
        }

        if (request.ParentAccountId.HasValue)
        {
            var parent = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == request.ParentAccountId.Value && a.CompanyId == request.CompanyId, cancellationToken)
                ?? throw new InvalidOperationException("Parent account must belong to the same company.");
        }

        var account = new Account
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            AccountCode = request.AccountCode.Trim().ToUpper(),
            AccountName = request.AccountName.Trim(),
            AccountType = request.AccountType,
            AccountNature = request.AccountNature,
            ParentAccountId = request.ParentAccountId,
            SystemRole = request.SystemRole,
            IsSystemAccount = false,
            IsActive = true,
            Description = request.Description
        };

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetAccountByIdAsync(account.Id, cancellationToken);
    }

    public async Task<AccountDto> UpdateAccountAsync(Guid accountId, UpdateAccountRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken)
            ?? throw new KeyNotFoundException($"Account {accountId} not found.");

        if (request.ParentAccountId.HasValue && request.ParentAccountId.Value == accountId)
        {
            throw new InvalidOperationException("An account cannot be its own parent.");
        }

        if (request.ParentAccountId.HasValue)
        {
            var parent = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == request.ParentAccountId.Value && a.CompanyId == account.CompanyId, cancellationToken)
                ?? throw new InvalidOperationException("Parent account must belong to the same company.");
        }

        account.AccountName = request.AccountName.Trim();
        account.ParentAccountId = request.ParentAccountId;
        account.Description = request.Description;
        account.IsActive = request.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetAccountByIdAsync(account.Id, cancellationToken);
    }

    public async Task<int> EnsureDefaultChartOfAccountsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        var count = await _context.Accounts.CountAsync(a => a.CompanyId == companyId, cancellationToken);
        if (count > 0)
            return count;

        var defaultAccounts = new List<Account>
        {
            // Assets (1000s)
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1000", AccountName = "Current Assets", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1010", AccountName = "Cash in Hand", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.CashInHand, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1020", AccountName = "Bank Accounts", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.Bank, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1030", AccountName = "Accounts Receivable (Debtors)", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.AccountsReceivable, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1040", AccountName = "Supplier Advances", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.SupplierAdvance, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1050", AccountName = "Inventory Asset", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.Inventory, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1060", AccountName = "Input CGST Receivable", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.InputCgst, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1070", AccountName = "Input SGST Receivable", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.InputSgst, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "1080", AccountName = "Input IGST Receivable", AccountType = AccountType.Asset, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.InputIgst, IsSystemAccount = true },

            // Liabilities (2000s)
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2000", AccountName = "Current Liabilities", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2010", AccountName = "Accounts Payable (Creditors)", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.AccountsPayable, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2020", AccountName = "Customer Advances", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.CustomerAdvance, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2030", AccountName = "Output CGST Payable", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.OutputCgst, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2040", AccountName = "Output SGST Payable", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.OutputSgst, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "2050", AccountName = "Output IGST Payable", AccountType = AccountType.Liability, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.OutputIgst, IsSystemAccount = true },

            // Equity (3000s)
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "3000", AccountName = "Equity", AccountType = AccountType.Equity, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "3010", AccountName = "Proprietor's Capital", AccountType = AccountType.Equity, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.Capital, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "3020", AccountName = "Proprietor's Drawings", AccountType = AccountType.Equity, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.Drawings, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "3030", AccountName = "Opening Balance Equity", AccountType = AccountType.Equity, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.OpeningBalanceEquity, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "3040", AccountName = "Retained Earnings", AccountType = AccountType.Equity, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },

            // Income (4000s)
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "4000", AccountName = "Operating Revenue", AccountType = AccountType.Income, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "4010", AccountName = "Sales Revenue", AccountType = AccountType.Income, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.SalesRevenue, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "4020", AccountName = "Sales Returns & Allowances", AccountType = AccountType.Income, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.SalesReturns, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "4090", AccountName = "Other Operating Income", AccountType = AccountType.Income, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.None, IsSystemAccount = false },

            // Expenses (5000s)
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5000", AccountName = "Cost of Goods Sold & Purchases", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5010", AccountName = "Purchases Account", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.Purchases, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5020", AccountName = "Purchase Returns & Allowances", AccountType = AccountType.Expense, AccountNature = AccountNature.Credit, SystemRole = SystemAccountRole.PurchaseReturns, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5030", AccountName = "Freight & Inward Charges", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = false },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5100", AccountName = "Operating Expenses", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = true },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5110", AccountName = "Rent Expense", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = false },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5120", AccountName = "Salaries & Wages", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = false },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5130", AccountName = "Electricity & Utilities", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.None, IsSystemAccount = false },
            new() { TenantId = tenantId, CompanyId = companyId, AccountCode = "5190", AccountName = "Round Off Difference", AccountType = AccountType.Expense, AccountNature = AccountNature.Debit, SystemRole = SystemAccountRole.RoundOff, IsSystemAccount = true }
        };

        _context.Accounts.AddRange(defaultAccounts);
        await _context.SaveChangesAsync(cancellationToken);

        // Link child accounts to parent group accounts
        var parent1000 = defaultAccounts.First(a => a.AccountCode == "1000");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("10") && a.AccountCode != "1000"))
            child.ParentAccountId = parent1000.Id;

        var parent2000 = defaultAccounts.First(a => a.AccountCode == "2000");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("20") && a.AccountCode != "2000"))
            child.ParentAccountId = parent2000.Id;

        var parent3000 = defaultAccounts.First(a => a.AccountCode == "3000");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("30") && a.AccountCode != "3000"))
            child.ParentAccountId = parent3000.Id;

        var parent4000 = defaultAccounts.First(a => a.AccountCode == "4000");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("40") && a.AccountCode != "4000"))
            child.ParentAccountId = parent4000.Id;

        var parent5000 = defaultAccounts.First(a => a.AccountCode == "5000");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("50") && a.AccountCode != "5000"))
            child.ParentAccountId = parent5000.Id;

        var parent5100 = defaultAccounts.First(a => a.AccountCode == "5100");
        foreach (var child in defaultAccounts.Where(a => a.AccountCode.StartsWith("51") && a.AccountCode != "5100"))
            child.ParentAccountId = parent5100.Id;

        await _context.SaveChangesAsync(cancellationToken);
        return defaultAccounts.Count;
    }

    public async Task<Account> GetSystemAccountAsync(Guid companyId, SystemAccountRole role, CancellationToken cancellationToken = default)
    {
        await EnsureDefaultChartOfAccountsAsync(companyId, cancellationToken);

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.SystemRole == role, cancellationToken);

        if (account != null)
            return account;

        throw new InvalidOperationException($"System account with role '{role}' not found for company {companyId}.");
    }

    // ==========================================
    // JOURNAL ENTRY & POSTING ENGINE
    // ==========================================

    private async Task<string> GenerateJournalNumberAsync(Guid companyId, int year, CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        var prefix = (company.TradeName ?? company.LegalName)
            .Replace(" ", "")
            .Replace(".", "")
            .ToUpper();

        if (prefix.Length > 4)
            prefix = prefix[..4];

        var sequence = await _context.JournalSequences
            .FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Year == year, cancellationToken);

        if (sequence == null)
        {
            sequence = new JournalSequence
            {
                TenantId = tenantId,
                CompanyId = companyId,
                Year = year,
                LastSequenceNumber = 0
            };
            _context.JournalSequences.Add(sequence);
        }

        sequence.LastSequenceNumber++;
        await _context.SaveChangesAsync(cancellationToken);

        return $"JRN-{prefix}-{year}-{sequence.LastSequenceNumber:D5}";
    }

    private void ValidateDoubleEntryInvariants(JournalEntry entry, List<Account> accounts)
    {
        if (entry.Lines == null || entry.Lines.Count < 2)
        {
            throw new InvalidOperationException("A double-entry journal entry must contain at least 2 lines.");
        }

        var totalDebit = entry.Lines.Sum(l => l.DebitAmount);
        var totalCredit = entry.Lines.Sum(l => l.CreditAmount);

        if (totalDebit <= 0m || totalCredit <= 0m)
        {
            throw new InvalidOperationException("Total journal debit and credit amounts must be greater than zero.");
        }

        if (Math.Abs(totalDebit - totalCredit) >= 0.001m)
        {
            throw new InvalidOperationException($"Double-entry invariant violation: Total Debits ({totalDebit:N2}) must equal Total Credits ({totalCredit:N2}). Difference: {(totalDebit - totalCredit):N2}.");
        }

        var accountMap = accounts.ToDictionary(a => a.Id);
        int lineIndex = 1;

        foreach (var line in entry.Lines)
        {
            line.LineNumber = lineIndex++;

            if (line.DebitAmount < 0m || line.CreditAmount < 0m)
            {
                throw new InvalidOperationException($"Journal line {line.LineNumber} contains negative amounts. Non-negative amounts are mandatory.");
            }

            if (line.DebitAmount > 0m && line.CreditAmount > 0m)
            {
                throw new InvalidOperationException($"Journal line {line.LineNumber} contains both debit ({line.DebitAmount:N2}) and credit ({line.CreditAmount:N2}). Exactly one must be non-zero.");
            }

            if (line.DebitAmount == 0m && line.CreditAmount == 0m)
            {
                throw new InvalidOperationException($"Journal line {line.LineNumber} has zero debit and zero credit. Each line must have a non-zero amount.");
            }

            if (!accountMap.TryGetValue(line.AccountId, out var acc))
            {
                throw new KeyNotFoundException($"Account {line.AccountId} does not exist.");
            }

            if (acc.CompanyId != entry.CompanyId)
            {
                throw new InvalidOperationException($"Account '{acc.AccountName}' ({acc.AccountCode}) belongs to another company. Cross-company account assignment is prohibited.");
            }
        }

        entry.TotalDebit = Math.Round(totalDebit, 2);
        entry.TotalCredit = Math.Round(totalCredit, 2);
    }

    public async Task<JournalEntryDto> CreateDraftJournalEntryAsync(
        CreateJournalEntryRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        if (request.BranchId.HasValue)
        {
            var branch = await _context.Branches
                .FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"Branch {request.BranchId} not found.");

            if (branch.CompanyId != request.CompanyId)
                throw new InvalidOperationException("Branch does not belong to the selected company.");
        }

        var accountIds = request.Lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await _context.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            JournalDate = request.JournalDate,
            SourceModule = JournalSourceModule.General,
            SourceDocumentType = "ManualJournal",
            Description = request.Description.Trim(),
            Status = JournalStatus.Draft,
            Notes = request.Notes,
            CreatedByUserId = userId
        };

        foreach (var l in request.Lines)
        {
            entry.Lines.Add(new JournalLine
            {
                TenantId = tenantId,
                AccountId = l.AccountId,
                DebitAmount = l.DebitAmount,
                CreditAmount = l.CreditAmount,
                Description = l.Description,
                CustomerId = l.CustomerId,
                SupplierId = l.SupplierId,
                BranchId = l.BranchId ?? request.BranchId
            });
        }

        ValidateDoubleEntryInvariants(entry, accounts);

        var year = entry.JournalDate.Year;
        entry.JournalNumber = await GenerateJournalNumberAsync(entry.CompanyId, year, cancellationToken);

        if (request.PostImmediately)
        {
            entry.Status = JournalStatus.Posted;
            entry.PostedAt = DateTime.UtcNow;
            entry.PostedByUserId = userId;
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetJournalEntryByIdAsync(entry.Id, cancellationToken);
    }

    public async Task<JournalEntryDto> PostDraftJournalEntryAsync(
        Guid journalEntryId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var entry = await _context.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.Id == journalEntryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Journal entry {journalEntryId} not found.");

        if (entry.Status != JournalStatus.Draft)
        {
            throw new InvalidOperationException($"Cannot post journal entry in status '{entry.Status}'. Only Draft entries can be posted.");
        }

        var accountIds = entry.Lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await _context.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        ValidateDoubleEntryInvariants(entry, accounts);

        entry.Status = JournalStatus.Posted;
        entry.PostedAt = DateTime.UtcNow;
        entry.PostedByUserId = userId;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetJournalEntryByIdAsync(entry.Id, cancellationToken);
    }

    public async Task<JournalEntryDto> PostJournalEntryAsync(
        JournalEntry entry,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Idempotency: Prevent duplicate posting of the same source document
        if (!string.IsNullOrWhiteSpace(entry.SourceDocumentType) && entry.SourceDocumentId.HasValue)
        {
            var existing = await _context.JournalEntries
                .FirstOrDefaultAsync(j => j.CompanyId == entry.CompanyId
                                       && j.SourceDocumentType == entry.SourceDocumentType
                                       && j.SourceDocumentId == entry.SourceDocumentId.Value
                                       && j.Status == JournalStatus.Posted, cancellationToken);

            if (existing != null)
            {
                throw new InvalidOperationException($"Source document '{entry.SourceDocumentType}' ID '{entry.SourceDocumentId}' has already been posted to Journal '{existing.JournalNumber}'. Duplicate posting is rejected.");
            }
        }

        var accountIds = entry.Lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await _context.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        ValidateDoubleEntryInvariants(entry, accounts);

        var year = entry.JournalDate.Year;
        if (string.IsNullOrWhiteSpace(entry.JournalNumber))
        {
            entry.JournalNumber = await GenerateJournalNumberAsync(entry.CompanyId, year, cancellationToken);
        }

        entry.TenantId = tenantId;
        entry.Status = JournalStatus.Posted;
        entry.PostedAt = DateTime.UtcNow;
        entry.PostedByUserId = userId;

        foreach (var line in entry.Lines)
        {
            line.TenantId = tenantId;
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetJournalEntryByIdAsync(entry.Id, cancellationToken);
    }

    public async Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid journalEntryId,
        string reason,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var original = await _context.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.Id == journalEntryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Journal entry {journalEntryId} not found.");

        if (original.Status != JournalStatus.Posted)
        {
            throw new InvalidOperationException($"Only Posted journal entries can be reversed. Current status: '{original.Status}'.");
        }

        if (original.ReversedByJournalEntryId.HasValue)
        {
            throw new InvalidOperationException($"Journal entry '{original.JournalNumber}' has already been reversed.");
        }

        var year = DateTime.UtcNow.Year;
        var reversalJournalNumber = await GenerateJournalNumberAsync(original.CompanyId, year, cancellationToken);

        var reversal = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = original.CompanyId,
            BranchId = original.BranchId,
            JournalNumber = reversalJournalNumber,
            JournalDate = DateTime.UtcNow,
            SourceModule = original.SourceModule,
            SourceDocumentType = "Reversal",
            SourceDocumentId = original.Id,
            SourceDocumentNumber = original.JournalNumber,
            Description = $"Reversal of {original.JournalNumber}: {reason.Trim()}",
            Status = JournalStatus.Posted,
            TotalDebit = original.TotalCredit,
            TotalCredit = original.TotalDebit,
            CreatedByUserId = userId,
            PostedByUserId = userId,
            PostedAt = DateTime.UtcNow,
            ReversalOfJournalEntryId = original.Id,
            Notes = $"Automatic reversal. Original: {original.JournalNumber}. Reason: {reason}"
        };

        int lineNum = 1;
        foreach (var line in original.Lines.OrderBy(l => l.LineNumber))
        {
            // Exact opposite amounts
            reversal.Lines.Add(new JournalLine
            {
                TenantId = tenantId,
                AccountId = line.AccountId,
                LineNumber = lineNum++,
                DebitAmount = line.CreditAmount,
                CreditAmount = line.DebitAmount,
                Description = $"Reversal: {line.Description ?? original.Description}",
                CustomerId = line.CustomerId,
                SupplierId = line.SupplierId,
                BranchId = line.BranchId
            });
        }

        _context.JournalEntries.Add(reversal);
        await _context.SaveChangesAsync(cancellationToken);

        original.Status = JournalStatus.Reversed;
        original.ReversedByJournalEntryId = reversal.Id;
        await _context.SaveChangesAsync(cancellationToken);

        return await GetJournalEntryByIdAsync(reversal.Id, cancellationToken);
    }

    public async Task<List<JournalEntryDto>> GetJournalEntriesAsync(
        Guid companyId,
        Guid? branchId = null,
        JournalStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.JournalEntries
            .Include(j => j.Company)
            .Include(j => j.Branch)
            .Include(j => j.CreatedByUser)
            .Include(j => j.PostedByUser)
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .Where(j => j.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(j => j.BranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(j => j.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(j => j.JournalDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(j => j.JournalDate <= toDate.Value);

        var list = await query
            .OrderByDescending(j => j.JournalDate)
            .ThenByDescending(j => j.JournalNumber)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapJournalEntryDto).ToList();
    }

    public async Task<JournalEntryDto> GetJournalEntryByIdAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var j = await _context.JournalEntries
            .Include(entry => entry.Company)
            .Include(entry => entry.Branch)
            .Include(entry => entry.CreatedByUser)
            .Include(entry => entry.PostedByUser)
            .Include(entry => entry.ReversalOf)
            .Include(entry => entry.Lines)
                .ThenInclude(l => l.Account)
            .Include(entry => entry.Lines)
                .ThenInclude(l => l.Customer)
            .Include(entry => entry.Lines)
                .ThenInclude(l => l.Supplier)
            .Include(entry => entry.Lines)
                .ThenInclude(l => l.Branch)
            .FirstOrDefaultAsync(entry => entry.Id == journalEntryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Journal entry {journalEntryId} not found.");

        return MapJournalEntryDto(j);
    }

    private static JournalEntryDto MapJournalEntryDto(JournalEntry j)
    {
        return new JournalEntryDto
        {
            Id = j.Id,
            CompanyId = j.CompanyId,
            CompanyName = j.Company?.TradeName ?? j.Company?.LegalName ?? string.Empty,
            BranchId = j.BranchId,
            BranchName = j.Branch?.Name,
            JournalNumber = j.JournalNumber,
            JournalDate = j.JournalDate,
            SourceModule = j.SourceModule,
            SourceDocumentType = j.SourceDocumentType,
            SourceDocumentId = j.SourceDocumentId,
            SourceDocumentNumber = j.SourceDocumentNumber,
            Description = j.Description,
            Status = j.Status,
            TotalDebit = j.TotalDebit,
            TotalCredit = j.TotalCredit,
            CreatedByUserId = j.CreatedByUserId,
            CreatedByUserName = j.CreatedByUser?.FullName ?? j.CreatedByUser?.Username,
            PostedByUserId = j.PostedByUserId,
            PostedByUserName = j.PostedByUser?.FullName ?? j.PostedByUser?.Username,
            PostedAt = j.PostedAt,
            ReversalOfJournalEntryId = j.ReversalOfJournalEntryId,
            ReversalOfJournalNumber = j.ReversalOf?.JournalNumber,
            ReversedByJournalEntryId = j.ReversedByJournalEntryId,
            Notes = j.Notes,
            LinesCount = j.Lines.Count,
            CreatedAt = j.CreatedAt,
            Lines = j.Lines.OrderBy(l => l.LineNumber).Select(l => new JournalLineDto
            {
                Id = l.Id,
                JournalEntryId = l.JournalEntryId,
                AccountId = l.AccountId,
                AccountCode = l.Account?.AccountCode ?? string.Empty,
                AccountName = l.Account?.AccountName ?? string.Empty,
                AccountType = l.Account?.AccountType ?? AccountType.Asset,
                LineNumber = l.LineNumber,
                DebitAmount = l.DebitAmount,
                CreditAmount = l.CreditAmount,
                Description = l.Description,
                CustomerId = l.CustomerId,
                CustomerName = l.Customer?.Name,
                SupplierId = l.SupplierId,
                SupplierName = l.Supplier?.Name,
                BranchId = l.BranchId,
                BranchName = l.Branch?.Name
            }).ToList()
        };
    }

    // ==========================================
    // GENERAL LEDGER REPORT & OPENING BALANCES
    // ==========================================

    public async Task<GeneralLedgerReportDto> GetGeneralLedgerReportAsync(
        GeneralLedgerFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (!filter.CompanyId.HasValue || filter.CompanyId.Value == Guid.Empty)
        {
            throw new ArgumentException("Company ID is required to generate the General Ledger report.");
        }

        var companyId = filter.CompanyId.Value;
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        Account? targetAccount = null;
        if (filter.AccountId.HasValue && filter.AccountId.Value != Guid.Empty)
        {
            targetAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == filter.AccountId.Value && a.CompanyId == companyId, cancellationToken)
                ?? throw new KeyNotFoundException($"Account {filter.AccountId.Value} not found.");
        }

        Branch? targetBranch = null;
        if (filter.BranchId.HasValue && filter.BranchId.Value != Guid.Empty)
        {
            targetBranch = await _context.Branches
                .FirstOrDefaultAsync(b => b.Id == filter.BranchId.Value, cancellationToken);
        }

        // Calculate opening balance before filter.FromDate
        decimal openingBalance = 0m;
        if (filter.FromDate.HasValue)
        {
            var priorQuery = _context.JournalLines
                .Include(l => l.JournalEntry)
                .Where(l => l.JournalEntry!.CompanyId == companyId
                         && l.JournalEntry.Status == JournalStatus.Posted
                         && l.JournalEntry.JournalDate < filter.FromDate.Value);

            if (targetAccount != null)
                priorQuery = priorQuery.Where(l => l.AccountId == targetAccount.Id);

            if (targetBranch != null)
                priorQuery = priorQuery.Where(l => l.BranchId == targetBranch.Id || l.JournalEntry!.BranchId == targetBranch.Id);

            var priorTotals = await priorQuery
                .GroupBy(l => 1)
                .Select(g => new { Debit = g.Sum(l => l.DebitAmount), Credit = g.Sum(l => l.CreditAmount) })
                .FirstOrDefaultAsync(cancellationToken);

            var priorDebit = priorTotals?.Debit ?? 0m;
            var priorCredit = priorTotals?.Credit ?? 0m;

            if (targetAccount != null)
            {
                openingBalance = (targetAccount.AccountNature == AccountNature.Debit)
                    ? (priorDebit - priorCredit)
                    : (priorCredit - priorDebit);
            }
            else
            {
                openingBalance = priorDebit - priorCredit;
            }
        }

        // Fetch movements during the period
        var query = _context.JournalLines
            .Include(l => l.JournalEntry)
                .ThenInclude(j => j!.Branch)
            .Include(l => l.Account)
            .Include(l => l.Customer)
            .Include(l => l.Supplier)
            .Where(l => l.JournalEntry!.CompanyId == companyId && l.JournalEntry.Status == JournalStatus.Posted);

        if (targetAccount != null)
            query = query.Where(l => l.AccountId == targetAccount.Id);

        if (targetBranch != null)
            query = query.Where(l => l.BranchId == targetBranch.Id || l.JournalEntry!.BranchId == targetBranch.Id);

        if (filter.FromDate.HasValue)
            query = query.Where(l => l.JournalEntry!.JournalDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(l => l.JournalEntry!.JournalDate <= filter.ToDate.Value);

        if (filter.SourceModule.HasValue)
            query = query.Where(l => l.JournalEntry!.SourceModule == filter.SourceModule.Value);

        if (!string.IsNullOrWhiteSpace(filter.JournalNumber))
            query = query.Where(l => l.JournalEntry!.JournalNumber.Contains(filter.JournalNumber.Trim()));

        var lines = await query
            .OrderBy(l => l.JournalEntry!.JournalDate)
            .ThenBy(l => l.JournalEntry!.JournalNumber)
            .ThenBy(l => l.LineNumber)
            .ToListAsync(cancellationToken);

        var entries = new List<GeneralLedgerEntryDto>();
        decimal runningBalance = openingBalance;
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;

        foreach (var l in lines)
        {
            totalDebit += l.DebitAmount;
            totalCredit += l.CreditAmount;

            var nature = targetAccount?.AccountNature ?? l.Account?.AccountNature ?? AccountNature.Debit;
            if (nature == AccountNature.Debit)
            {
                runningBalance += (l.DebitAmount - l.CreditAmount);
            }
            else
            {
                runningBalance += (l.CreditAmount - l.DebitAmount);
            }

            var partyName = l.Customer?.Name ?? l.Supplier?.Name;

            entries.Add(new GeneralLedgerEntryDto
            {
                JournalEntryId = l.JournalEntryId,
                JournalLineId = l.Id,
                JournalNumber = l.JournalEntry!.JournalNumber,
                JournalDate = l.JournalEntry.JournalDate,
                SourceModule = l.JournalEntry.SourceModule,
                SourceDocumentType = l.JournalEntry.SourceDocumentType,
                SourceDocumentNumber = l.JournalEntry.SourceDocumentNumber,
                AccountId = l.AccountId,
                AccountCode = l.Account?.AccountCode ?? string.Empty,
                AccountName = l.Account?.AccountName ?? string.Empty,
                Description = l.Description ?? l.JournalEntry.Description,
                DebitAmount = l.DebitAmount,
                CreditAmount = l.CreditAmount,
                RunningBalance = runningBalance,
                BranchName = l.Branch?.Name ?? l.JournalEntry.Branch?.Name,
                CustomerOrSupplierName = partyName
            });
        }

        var netMovement = totalDebit - totalCredit;
        var closingBalance = openingBalance + ((targetAccount?.AccountNature == AccountNature.Credit) ? -netMovement : netMovement);

        return new GeneralLedgerReportDto
        {
            CompanyId = company.Id,
            CompanyName = company.TradeName ?? company.LegalName,
            BranchId = targetBranch?.Id,
            BranchName = targetBranch?.Name,
            AccountId = targetAccount?.Id,
            AccountCode = targetAccount?.AccountCode,
            AccountName = targetAccount?.AccountName,
            AccountType = targetAccount?.AccountType,
            AccountNature = targetAccount?.AccountNature,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            OpeningBalance = openingBalance,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            NetMovement = netMovement,
            ClosingBalance = closingBalance,
            Entries = entries
        };
    }

    public async Task<JournalEntryDto> PostOpeningBalancesAsync(
        PostOpeningBalancesRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        // Check duplicate opening balance posting for same company & date
        var existing = await _context.JournalEntries
            .AnyAsync(j => j.CompanyId == request.CompanyId
                        && j.SourceModule == JournalSourceModule.OpeningBalance
                        && j.JournalDate.Date == request.AsOfDate.Date
                        && j.Status == JournalStatus.Posted, cancellationToken);

        if (existing)
        {
            throw new InvalidOperationException($"Opening balances for company '{company.TradeName ?? company.LegalName}' on date '{request.AsOfDate:yyyy-MM-dd}' have already been posted.");
        }

        var accountIds = request.Lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await _context.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            JournalDate = request.AsOfDate,
            SourceModule = JournalSourceModule.OpeningBalance,
            SourceDocumentType = "OpeningBalance",
            SourceDocumentNumber = request.ReferenceNumber,
            Description = $"Opening Balance Entry as of {request.AsOfDate:dd/MM/yyyy}",
            Status = JournalStatus.Draft,
            Notes = request.Notes,
            CreatedByUserId = userId
        };

        foreach (var l in request.Lines)
        {
            entry.Lines.Add(new JournalLine
            {
                TenantId = tenantId,
                AccountId = l.AccountId,
                DebitAmount = l.DebitAmount,
                CreditAmount = l.CreditAmount,
                Description = l.Description ?? "Opening Balance",
                CustomerId = l.CustomerId,
                SupplierId = l.SupplierId,
                BranchId = l.BranchId
            });
        }

        ValidateDoubleEntryInvariants(entry, accounts);

        var year = entry.JournalDate.Year;
        entry.JournalNumber = await GenerateJournalNumberAsync(entry.CompanyId, year, cancellationToken);
        entry.Status = JournalStatus.Posted;
        entry.PostedAt = DateTime.UtcNow;
        entry.PostedByUserId = userId;

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetJournalEntryByIdAsync(entry.Id, cancellationToken);
    }

    // ==========================================
    // OPERATIONAL MODULE INTEGRATION POSTINGS
    // ==========================================

    public async Task<JournalEntryDto> PostSaleInvoiceJournalAsync(
        Guid saleId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var sale = await _context.Sales
            .Include(s => s.Payments)
            .Include(s => s.PaymentAllocations)
            .Include(s => s.Company)
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Sale {saleId} not found.");

        if (!sale.CompanyId.HasValue)
            throw new InvalidOperationException("Sale is not assigned to a company.");

        var companyId = sale.CompanyId.Value;

        // Fetch system accounts for company
        var arAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsReceivable, cancellationToken);
        var cashAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.CashInHand, cancellationToken);
        var bankAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.Bank, cancellationToken);
        var salesRevenueAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.SalesRevenue, cancellationToken);
        var outputCgstAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.OutputCgst, cancellationToken);
        var outputSgstAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.OutputSgst, cancellationToken);
        var outputIgstAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.OutputIgst, cancellationToken);
        var roundOffAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.RoundOff, cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = sale.BranchId,
            JournalDate = sale.InvoiceDate,
            SourceModule = JournalSourceModule.Sales,
            SourceDocumentType = nameof(Sale),
            SourceDocumentId = sale.Id,
            SourceDocumentNumber = sale.InvoiceNumber,
            Description = $"Sales Invoice {sale.InvoiceNumber} - {sale.CustomerName}",
            CreatedByUserId = userId ?? sale.UserId
        };

        // 1. DEBITS: Payments and Accounts Receivable
        decimal totalPaidCash = sale.Payments
            .Where(p => p.PaymentMethod == PaymentMethodType.Cash)
            .Sum(p => p.Amount);

        decimal totalPaidBank = sale.Payments
            .Where(p => p.PaymentMethod == PaymentMethodType.UPI || p.PaymentMethod == PaymentMethodType.Card || p.PaymentMethod == PaymentMethodType.Other)
            .Sum(p => p.Amount);

        if (totalPaidCash == 0m && totalPaidBank == 0m && sale.PaidAmount > 0m)
        {
            if (sale.PrimaryPaymentMethod == PaymentMethodType.Cash)
                totalPaidCash = sale.PaidAmount;
            else
                totalPaidBank = sale.PaidAmount;
        }

        var balanceDue = sale.BalanceDue;
        if (balanceDue == 0m && (totalPaidCash + totalPaidBank) < sale.GrandTotal)
        {
            balanceDue = Math.Max(0m, sale.GrandTotal - (totalPaidCash + totalPaidBank));
        }

        if (totalPaidCash > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = cashAccount.Id,
                DebitAmount = totalPaidCash,
                CreditAmount = 0m,
                Description = $"Cash received - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        if (totalPaidBank > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = bankAccount.Id,
                DebitAmount = totalPaidBank,
                CreditAmount = 0m,
                Description = $"Bank/UPI received - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        if (balanceDue > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = arAccount.Id,
                DebitAmount = balanceDue,
                CreditAmount = 0m,
                Description = $"Accounts Receivable - Invoice {sale.InvoiceNumber}",
                CustomerId = sale.CustomerId,
                BranchId = sale.BranchId
            });
        }

        // Round Off Debit if round-off reduced the bill
        if (sale.RoundOffAmount < 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = roundOffAccount.Id,
                DebitAmount = Math.Abs(sale.RoundOffAmount),
                CreditAmount = 0m,
                Description = $"Round off discount - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        // 2. CREDITS: Sales Revenue & Output Taxes
        decimal taxableAmount = sale.TaxableAmount > 0m ? sale.TaxableAmount : (sale.GrandTotal - sale.TotalTaxAmount - sale.RoundOffAmount);
        if (taxableAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = salesRevenueAccount.Id,
                DebitAmount = 0m,
                CreditAmount = taxableAmount,
                Description = $"Sales Revenue - Invoice {sale.InvoiceNumber}",
                CustomerId = sale.CustomerId,
                BranchId = sale.BranchId
            });
        }

        if (sale.CgstAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = outputCgstAccount.Id,
                DebitAmount = 0m,
                CreditAmount = sale.CgstAmount,
                Description = $"Output CGST - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        if (sale.SgstAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = outputSgstAccount.Id,
                DebitAmount = 0m,
                CreditAmount = sale.SgstAmount,
                Description = $"Output SGST - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        if (sale.IgstAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = outputIgstAccount.Id,
                DebitAmount = 0m,
                CreditAmount = sale.IgstAmount,
                Description = $"Output IGST - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        // Round Off Credit if round-off added to the bill
        if (sale.RoundOffAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = roundOffAccount.Id,
                DebitAmount = 0m,
                CreditAmount = sale.RoundOffAmount,
                Description = $"Round off addition - Invoice {sale.InvoiceNumber}",
                BranchId = sale.BranchId
            });
        }

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostSalesReturnJournalAsync(
        Guid salesReturnId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var sr = await _context.SalesReturns
            .Include(r => r.OriginalSale)
                .ThenInclude(s => s!.Customer)
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == salesReturnId, cancellationToken)
            ?? throw new KeyNotFoundException($"Sales return {salesReturnId} not found.");

        var sale = sr.OriginalSale ?? throw new InvalidOperationException("Associated original sale not found.");
        var companyId = sale.CompanyId ?? throw new InvalidOperationException("Sale company not found.");

        var salesReturnAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.SalesReturns, cancellationToken);
        var arAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsReceivable, cancellationToken);
        var cashAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.CashInHand, cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = sr.BranchId,
            JournalDate = sr.ReturnDate,
            SourceModule = JournalSourceModule.Sales,
            SourceDocumentType = nameof(SalesReturn),
            SourceDocumentId = sr.Id,
            SourceDocumentNumber = sr.ReturnNumber,
            Description = $"Sales Return {sr.ReturnNumber} - Original Inv {sale.InvoiceNumber}",
            CreatedByUserId = userId
        };

        decimal returnTotal = sr.RefundAmount > 0m ? sr.RefundAmount : sr.Items.Sum(i => i.RefundAmount);
        if (returnTotal <= 0m)
            returnTotal = sr.Items.Sum(i => i.Quantity * i.UnitPrice);

        // DEBIT: Sales Returns
        entry.Lines.Add(new JournalLine
        {
            AccountId = salesReturnAccount.Id,
            DebitAmount = returnTotal,
            CreditAmount = 0m,
            Description = $"Sales Return - Return {sr.ReturnNumber}",
            CustomerId = sale.CustomerId,
            BranchId = sr.BranchId
        });

        // CREDIT: Cash if refunded, or AR Credit Note
        if (sr.RefundPaymentMethod == PaymentMethodType.Cash)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = cashAccount.Id,
                DebitAmount = 0m,
                CreditAmount = returnTotal,
                Description = $"Cash refund - Return {sr.ReturnNumber}",
                CustomerId = sale.CustomerId,
                BranchId = sr.BranchId
            });
        }
        else
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = arAccount.Id,
                DebitAmount = 0m,
                CreditAmount = returnTotal,
                Description = $"Credit Note against AR - Return {sr.ReturnNumber}",
                CustomerId = sale.CustomerId,
                BranchId = sr.BranchId
            });
        }

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostCustomerPaymentJournalAsync(
        Guid paymentId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var payment = await _context.CustomerPayments
            .Include(p => p.Customer)
            .Include(p => p.Allocations)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer payment {paymentId} not found.");

        var companyId = payment.CompanyId;
        var cashAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.CashInHand, cancellationToken);
        var bankAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.Bank, cancellationToken);
        var arAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsReceivable, cancellationToken);
        var customerAdvanceAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.CustomerAdvance, cancellationToken);

        var depositAccount = (payment.PaymentMethod == PaymentMethodType.Cash) ? cashAccount : bankAccount;

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            JournalDate = payment.PaymentDate,
            SourceModule = JournalSourceModule.CustomerAR,
            SourceDocumentType = nameof(CustomerPayment),
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            Description = $"Customer Payment Receipt {payment.PaymentNumber} - {payment.Customer?.Name}",
            CreatedByUserId = userId
        };

        // DEBIT: Cash / Bank
        entry.Lines.Add(new JournalLine
        {
            AccountId = depositAccount.Id,
            DebitAmount = payment.Amount,
            CreditAmount = 0m,
            Description = $"Payment received via {payment.PaymentMethod} - {payment.PaymentNumber}",
            BranchId = payment.BranchId
        });

        // CREDIT: AR for allocated amount
        if (payment.AllocatedAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = arAccount.Id,
                DebitAmount = 0m,
                CreditAmount = payment.AllocatedAmount,
                Description = $"Invoice payment allocation - {payment.PaymentNumber}",
                CustomerId = payment.CustomerId,
                BranchId = payment.BranchId
            });
        }

        // CREDIT: Customer Advance Liability for unallocated balance
        if (payment.UnallocatedAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = customerAdvanceAccount.Id,
                DebitAmount = 0m,
                CreditAmount = payment.UnallocatedAmount,
                Description = $"Customer Advance received - {payment.PaymentNumber}",
                CustomerId = payment.CustomerId,
                BranchId = payment.BranchId
            });
        }

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostCustomerPaymentReversalJournalAsync(
        Guid paymentId,
        string reason,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var payment = await _context.CustomerPayments
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer payment {paymentId} not found.");

        var originalEntry = await _context.JournalEntries
            .FirstOrDefaultAsync(j => j.CompanyId == payment.CompanyId
                                   && j.SourceDocumentType == nameof(CustomerPayment)
                                   && j.SourceDocumentId == payment.Id
                                   && j.Status == JournalStatus.Posted, cancellationToken);

        if (originalEntry == null)
        {
            throw new InvalidOperationException($"Original journal entry for payment '{payment.PaymentNumber}' not found or not posted.");
        }

        return await ReverseJournalEntryAsync(originalEntry.Id, reason, userId ?? Guid.Empty, cancellationToken);
    }

    public async Task<JournalEntryDto> PostSupplierInvoiceJournalAsync(
        Guid invoiceId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var invoice = await _context.SupplierInvoices
            .Include(i => i.Supplier)
            .Include(i => i.Branch)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier invoice {invoiceId} not found.");

        var companyId = invoice.CompanyId;
        var purchaseAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.Purchases, cancellationToken);
        var apAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsPayable, cancellationToken);
        var inputCgstAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.InputCgst, cancellationToken);
        var inputSgstAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.InputSgst, cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = invoice.BranchId,
            JournalDate = invoice.InvoiceDate,
            SourceModule = JournalSourceModule.Purchases,
            SourceDocumentType = nameof(SupplierInvoice),
            SourceDocumentId = invoice.Id,
            SourceDocumentNumber = invoice.SupplierInvoiceNumber,
            Description = $"Supplier Invoice {invoice.SupplierInvoiceNumber} - {invoice.Supplier?.Name}",
            CreatedByUserId = userId
        };

        // DEBITS: Purchases & Input Taxes
        decimal taxableAmount = invoice.TaxableAmount > 0m ? invoice.TaxableAmount : (invoice.GrandTotal - invoice.TaxAmount);
        entry.Lines.Add(new JournalLine
        {
            AccountId = purchaseAccount.Id,
            DebitAmount = taxableAmount,
            CreditAmount = 0m,
            Description = $"Purchases - Bill {invoice.SupplierInvoiceNumber}",
            SupplierId = invoice.SupplierId,
            BranchId = invoice.BranchId
        });

        if (invoice.TaxAmount > 0m)
        {
            var halfTax = Math.Round(invoice.TaxAmount / 2m, 2);
            var otherHalf = invoice.TaxAmount - halfTax;

            entry.Lines.Add(new JournalLine
            {
                AccountId = inputCgstAccount.Id,
                DebitAmount = halfTax,
                CreditAmount = 0m,
                Description = $"Input CGST - Bill {invoice.SupplierInvoiceNumber}",
                BranchId = invoice.BranchId
            });

            entry.Lines.Add(new JournalLine
            {
                AccountId = inputSgstAccount.Id,
                DebitAmount = otherHalf,
                CreditAmount = 0m,
                Description = $"Input SGST - Bill {invoice.SupplierInvoiceNumber}",
                BranchId = invoice.BranchId
            });
        }

        // CREDIT: Accounts Payable
        entry.Lines.Add(new JournalLine
        {
            AccountId = apAccount.Id,
            DebitAmount = 0m,
            CreditAmount = invoice.GrandTotal,
            Description = $"Accounts Payable - Bill {invoice.SupplierInvoiceNumber}",
            SupplierId = invoice.SupplierId,
            BranchId = invoice.BranchId
        });

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostSupplierReturnJournalAsync(
        Guid supplierReturnId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var sr = await _context.SupplierReturns
            .Include(r => r.Supplier)
            .Include(r => r.Branch)
            .FirstOrDefaultAsync(r => r.Id == supplierReturnId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier return {supplierReturnId} not found.");

        var branch = sr.Branch ?? throw new InvalidOperationException("Return branch not found.");
        var companyId = branch.CompanyId;

        var purchaseReturnsAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.PurchaseReturns, cancellationToken);
        var apAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsPayable, cancellationToken);

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = sr.BranchId,
            JournalDate = sr.ReturnDate,
            SourceModule = JournalSourceModule.Purchases,
            SourceDocumentType = nameof(SupplierReturn),
            SourceDocumentId = sr.Id,
            SourceDocumentNumber = sr.ReturnNumber,
            Description = $"Debit Note {sr.ReturnNumber} - {sr.Supplier?.Name}",
            CreatedByUserId = userId
        };

        // DEBITS: AP Debit
        entry.Lines.Add(new JournalLine
        {
            AccountId = apAccount.Id,
            DebitAmount = sr.TotalAmount,
            CreditAmount = 0m,
            Description = $"Debit Note against AP - {sr.ReturnNumber}",
            SupplierId = sr.SupplierId,
            BranchId = sr.BranchId
        });

        // CREDITS: Purchase Returns
        entry.Lines.Add(new JournalLine
        {
            AccountId = purchaseReturnsAccount.Id,
            DebitAmount = 0m,
            CreditAmount = sr.TotalAmount,
            Description = $"Purchase Return - {sr.ReturnNumber}",
            SupplierId = sr.SupplierId,
            BranchId = sr.BranchId
        });

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostSupplierPaymentJournalAsync(
        Guid paymentId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var payment = await _context.SupplierPayments
            .Include(p => p.Supplier)
            .Include(p => p.Allocations)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier payment {paymentId} not found.");

        var companyId = payment.CompanyId;
        var cashAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.CashInHand, cancellationToken);
        var bankAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.Bank, cancellationToken);
        var apAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.AccountsPayable, cancellationToken);
        var supplierAdvanceAccount = await GetSystemAccountAsync(companyId, SystemAccountRole.SupplierAdvance, cancellationToken);

        var paymentAccount = (payment.PaymentMethod == SupplierPaymentMethod.Cash) ? cashAccount : bankAccount;

        var entry = new JournalEntry
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = payment.BranchId,
            JournalDate = payment.PaymentDate,
            SourceModule = JournalSourceModule.SupplierAP,
            SourceDocumentType = nameof(SupplierPayment),
            SourceDocumentId = payment.Id,
            SourceDocumentNumber = payment.PaymentNumber,
            Description = $"Supplier Payment Voucher {payment.PaymentNumber} - {payment.Supplier?.Name}",
            CreatedByUserId = userId
        };

        // DEBITS: AP for allocated amount + Supplier Advance for unallocated amount
        if (payment.AllocatedAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = apAccount.Id,
                DebitAmount = payment.AllocatedAmount,
                CreditAmount = 0m,
                Description = $"Supplier invoice payment - {payment.PaymentNumber}",
                SupplierId = payment.SupplierId,
                BranchId = payment.BranchId
            });
        }

        if (payment.UnallocatedAmount > 0m)
        {
            entry.Lines.Add(new JournalLine
            {
                AccountId = supplierAdvanceAccount.Id,
                DebitAmount = payment.UnallocatedAmount,
                CreditAmount = 0m,
                Description = $"Supplier Advance paid - {payment.PaymentNumber}",
                SupplierId = payment.SupplierId,
                BranchId = payment.BranchId
            });
        }

        // CREDIT: Cash / Bank
        entry.Lines.Add(new JournalLine
        {
            AccountId = paymentAccount.Id,
            DebitAmount = 0m,
            CreditAmount = payment.Amount,
            Description = $"Disbursed via {payment.PaymentMethod} - {payment.PaymentNumber}",
            BranchId = payment.BranchId
        });

        return await PostJournalEntryAsync(entry, userId, cancellationToken);
    }

    public async Task<JournalEntryDto> PostSupplierPaymentReversalJournalAsync(
        Guid paymentId,
        string reason,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var payment = await _context.SupplierPayments
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier payment {paymentId} not found.");

        var originalEntry = await _context.JournalEntries
            .FirstOrDefaultAsync(j => j.CompanyId == payment.CompanyId
                                   && j.SourceDocumentType == nameof(SupplierPayment)
                                   && j.SourceDocumentId == payment.Id
                                   && j.Status == JournalStatus.Posted, cancellationToken);

        if (originalEntry == null)
        {
            throw new InvalidOperationException($"Original journal entry for payment voucher '{payment.PaymentNumber}' not found or not posted.");
        }

        return await ReverseJournalEntryAsync(originalEntry.Id, reason, userId ?? Guid.Empty, cancellationToken);
    }
}
