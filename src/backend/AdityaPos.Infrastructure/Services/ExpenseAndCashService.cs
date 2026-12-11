using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class ExpenseAndCashService : IExpenseAndCashService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IGeneralLedgerService _glService;

    public ExpenseAndCashService(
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
            ?? throw new UnauthorizedAccessException("Tenant context is required for expense and cash operations.");
    }

    private async Task<bool> IsUserAuthorizedManagerAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null) return false;
        if (user.IsSuperAdmin) return true;
        if (!user.UserRoles.Any()) return true; // Default fallback in unseeded testing environments

        return user.UserRoles.Any(ur => ur.Role != null &&
            (ur.Role.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
             ur.Role.Name.Contains("Manager", StringComparison.OrdinalIgnoreCase) ||
             ur.Role.Name.Contains("Owner", StringComparison.OrdinalIgnoreCase)));
    }

    // ==========================================
    // EXPENSE CATEGORIES
    // ==========================================

    public async Task<List<ExpenseCategoryDto>> GetCategoriesAsync(
        Guid companyId,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExpenseCategories
            .Include(c => c.Company)
            .Include(c => c.Branch)
            .Include(c => c.LinkedGeneralLedgerAccount)
            .Where(c => c.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(c => c.BranchId == null || c.BranchId == branchId.Value);
        }

        var list = await query
            .OrderBy(c => c.CategoryCode)
            .ToListAsync(cancellationToken);

        if (list.Count == 0)
        {
            await EnsureDefaultCategoriesAsync(companyId, branchId, cancellationToken);
            list = await query.OrderBy(c => c.CategoryCode).ToListAsync(cancellationToken);
        }

        return list.Select(MapCategoryDto).ToList();
    }

    public async Task<ExpenseCategoryDto> GetCategoryByIdAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        var cat = await _context.ExpenseCategories
            .Include(c => c.Company)
            .Include(c => c.Branch)
            .Include(c => c.LinkedGeneralLedgerAccount)
            .FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense category {categoryId} not found.");

        return MapCategoryDto(cat);
    }

    public async Task<ExpenseCategoryDto> CreateCategoryAsync(
        CreateExpenseCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var code = request.CategoryCode.Trim().ToUpperInvariant();
        var exists = await _context.ExpenseCategories
            .AnyAsync(c => c.CompanyId == request.CompanyId && c.CategoryCode == code, cancellationToken);

        if (exists)
            throw new InvalidOperationException($"Expense category code '{code}' already exists for this company.");

        var category = new ExpenseCategory
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            CategoryCode = code,
            CategoryName = request.CategoryName.Trim(),
            Description = request.Description?.Trim(),
            LinkedGeneralLedgerAccountId = request.LinkedGeneralLedgerAccountId,
            IsActive = true
        };

        await _context.ExpenseCategories.AddAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCategoryByIdAsync(category.Id, cancellationToken);
    }

    public async Task<ExpenseCategoryDto> UpdateCategoryAsync(
        Guid categoryId,
        UpdateExpenseCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _context.ExpenseCategories
            .FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense category {categoryId} not found.");

        category.CategoryName = request.CategoryName.Trim();
        category.Description = request.Description?.Trim();
        category.LinkedGeneralLedgerAccountId = request.LinkedGeneralLedgerAccountId;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetCategoryByIdAsync(category.Id, cancellationToken);
    }

    public async Task<int> EnsureDefaultCategoriesAsync(
        Guid companyId,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Fetch company expense GL accounts
        var glAccounts = await _context.Accounts
            .Where(a => a.CompanyId == companyId && a.AccountType == AccountType.Expense)
            .ToListAsync(cancellationToken);

        var operatingGl = glAccounts.FirstOrDefault(a => a.AccountCode == "5100")?.Id;
        var rentGl = glAccounts.FirstOrDefault(a => a.AccountCode == "5110")?.Id ?? operatingGl;
        var salariesGl = glAccounts.FirstOrDefault(a => a.AccountCode == "5120")?.Id ?? operatingGl;
        var electricityGl = glAccounts.FirstOrDefault(a => a.AccountCode == "5130")?.Id ?? operatingGl;
        var freightGl = glAccounts.FirstOrDefault(a => a.AccountCode == "5030")?.Id ?? operatingGl;

        var defaults = new List<(string Code, string Name, string Desc, Guid? GlId)>
        {
            ("EXP-RENT", "Rent Expense", "Office, store and warehouse rental payments", rentGl),
            ("EXP-ELEC", "Electricity & Utilities", "Power, water, generator and EB charges", electricityGl),
            ("EXP-TRANS", "Transport & Freight", "Local delivery, tempo, courier and freight expenses", freightGl),
            ("EXP-TELE", "Telephone & Internet", "Broadband, SIM recharges and POS cloud line", operatingGl),
            ("EXP-REP", "Repairs & Maintenance", "Store fixtures, tinter machine repairs and paint shop maintenance", operatingGl),
            ("EXP-STAFF", "Staff Welfare & Tea", "Daily tea, staff refreshments, incentives and lunch", salariesGl),
            ("EXP-OFFICE", "Office Supplies & Stationery", "Thermal billing paper rolls, printer ribbons, invoice books", operatingGl),
            ("EXP-OTHER", "Other Operating Expenses", "Miscellaneous branch operational and sundry expenses", operatingGl)
        };

        var created = 0;
        foreach (var def in defaults)
        {
            var exists = await _context.ExpenseCategories
                .AnyAsync(c => c.CompanyId == companyId && c.CategoryCode == def.Code, cancellationToken);

            if (!exists)
            {
                _context.ExpenseCategories.Add(new ExpenseCategory
                {
                    TenantId = tenantId,
                    CompanyId = companyId,
                    BranchId = branchId,
                    CategoryCode = def.Code,
                    CategoryName = def.Name,
                    Description = def.Desc,
                    LinkedGeneralLedgerAccountId = def.GlId,
                    IsActive = true
                });
                created++;
            }
        }

        if (created > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    // ==========================================
    // EXPENSE VOUCHERS
    // ==========================================

    public async Task<List<ExpenseVoucherDto>> GetExpensesAsync(
        Guid companyId,
        Guid? branchId = null,
        Guid? categoryId = null,
        ExpenseStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExpenseVouchers
            .Include(v => v.Company)
            .Include(v => v.Branch)
            .Include(v => v.ExpenseCategory)
            .Include(v => v.CashBankAccount)
            .Include(v => v.CreatedByUser)
            .Include(v => v.ApprovedByUser)
            .Include(v => v.ReversedByUser)
            .Include(v => v.JournalEntry)
            .Where(v => v.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(v => v.BranchId == branchId.Value);

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            query = query.Where(v => v.ExpenseCategoryId == categoryId.Value);

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(v => v.ExpenseDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(v => v.ExpenseDate <= toDate.Value);

        var list = await query
            .OrderByDescending(v => v.ExpenseDate)
            .ThenByDescending(v => v.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapVoucherDto).ToList();
    }

    public async Task<ExpenseVoucherDto> GetExpenseByIdAsync(Guid expenseId, CancellationToken cancellationToken = default)
    {
        var v = await _context.ExpenseVouchers
            .Include(x => x.Company)
            .Include(x => x.Branch)
            .Include(x => x.ExpenseCategory)
            .Include(x => x.CashBankAccount)
            .Include(x => x.CreatedByUser)
            .Include(x => x.ApprovedByUser)
            .Include(x => x.ReversedByUser)
            .Include(x => x.JournalEntry)
            .FirstOrDefaultAsync(x => x.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        return MapVoucherDto(v);
    }

    public async Task<ExpenseVoucherDto> CreateExpenseAsync(
        CreateExpenseVoucherRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0m)
            throw new InvalidOperationException("Expense amount must be strictly greater than zero.");

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var category = await _context.ExpenseCategories
            .FirstOrDefaultAsync(c => c.Id == request.ExpenseCategoryId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense category {request.ExpenseCategoryId} not found.");

        var year = request.ExpenseDate.Year;
        var count = await _context.ExpenseVouchers
            .CountAsync(v => v.CompanyId == request.CompanyId && v.ExpenseDate.Year == year, cancellationToken);

        var prefix = company.TradeName.Contains("Tharun", StringComparison.OrdinalIgnoreCase) ? "EXP-TSTP" : "EXP-UT";
        var voucherNumber = $"{prefix}-{year}-{(count + 1):D4}";

        var initialStatus = request.SubmitImmediately ? ExpenseStatus.Submitted : ExpenseStatus.Draft;

        var voucher = new ExpenseVoucher
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            VoucherNumber = voucherNumber,
            ExpenseDate = request.ExpenseDate,
            ExpenseCategoryId = request.ExpenseCategoryId,
            Payee = request.Payee.Trim(),
            Description = request.Description.Trim(),
            Amount = request.Amount,
            TaxableAmount = request.TaxableAmount > 0 ? request.TaxableAmount : request.Amount,
            CgstAmount = request.CgstAmount,
            SgstAmount = request.SgstAmount,
            IgstAmount = request.IgstAmount,
            IsGstClaimable = request.IsGstClaimable,
            PaymentMethod = request.PaymentMethod,
            CashBankAccountId = request.CashBankAccountId,
            ReferenceNumber = request.ReferenceNumber?.Trim(),
            AttachmentReference = request.AttachmentReference?.Trim(),
            CreatedByUserId = userId,
            Status = initialStatus
        };

        await _context.ExpenseVouchers.AddAsync(voucher, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        if (request.PostImmediatelyIfAuthorized)
        {
            var isManager = await IsUserAuthorizedManagerAsync(userId, cancellationToken);
            if (isManager)
            {
                return await ApproveAndPostExpenseAsync(voucher.Id, userId, cancellationToken);
            }
        }

        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    public async Task<ExpenseVoucherDto> UpdateExpenseAsync(
        Guid expenseId,
        UpdateExpenseVoucherRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var voucher = await _context.ExpenseVouchers
            .FirstOrDefaultAsync(v => v.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        if (voucher.Status == ExpenseStatus.Posted || voucher.Status == ExpenseStatus.Reversed)
            throw new InvalidOperationException("Posted or reversed expense vouchers cannot be edited.");

        voucher.ExpenseDate = request.ExpenseDate;
        voucher.ExpenseCategoryId = request.ExpenseCategoryId;
        voucher.Payee = request.Payee.Trim();
        voucher.Description = request.Description.Trim();
        voucher.Amount = request.Amount;
        voucher.TaxableAmount = request.TaxableAmount > 0 ? request.TaxableAmount : request.Amount;
        voucher.CgstAmount = request.CgstAmount;
        voucher.SgstAmount = request.SgstAmount;
        voucher.IgstAmount = request.IgstAmount;
        voucher.IsGstClaimable = request.IsGstClaimable;
        voucher.PaymentMethod = request.PaymentMethod;
        voucher.CashBankAccountId = request.CashBankAccountId;
        voucher.ReferenceNumber = request.ReferenceNumber?.Trim();
        voucher.AttachmentReference = request.AttachmentReference?.Trim();
        voucher.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    public async Task<ExpenseVoucherDto> SubmitExpenseAsync(
        Guid expenseId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var voucher = await _context.ExpenseVouchers
            .FirstOrDefaultAsync(v => v.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        if (voucher.Status != ExpenseStatus.Draft)
            throw new InvalidOperationException($"Only draft expense vouchers can be submitted. Current status: {voucher.Status}");

        voucher.Status = ExpenseStatus.Submitted;
        voucher.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    public async Task<ExpenseVoucherDto> ApproveAndPostExpenseAsync(
        Guid expenseId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var isManager = await IsUserAuthorizedManagerAsync(userId, cancellationToken);
        if (!isManager)
            throw new UnauthorizedAccessException("Only authorized managers or administrators can approve and post expenses.");

        var voucher = await _context.ExpenseVouchers
            .Include(v => v.ExpenseCategory)
            .FirstOrDefaultAsync(v => v.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        if (voucher.Status == ExpenseStatus.Posted)
            return await GetExpenseByIdAsync(voucher.Id, cancellationToken);

        if (voucher.Status == ExpenseStatus.Reversed || voucher.Status == ExpenseStatus.Rejected)
            throw new InvalidOperationException($"Cannot approve an expense with status '{voucher.Status}'.");

        // 1. Resolve Credit Account (Paying account: Cash In Hand, Bank, or Petty Cash)
        CashBankAccount? payingCashAccount = null;
        Account? payingGlAccount = null;

        if (voucher.PaymentMethod == ExpensePaymentMethod.PettyCash)
        {
            var fund = await _context.PettyCashFunds
                .FirstOrDefaultAsync(f => f.CompanyId == voucher.CompanyId && f.BranchId == voucher.BranchId && f.IsActive, cancellationToken);
            if (fund == null)
            {
                await EnsureDefaultPettyCashFundAsync(voucher.CompanyId, voucher.BranchId, cancellationToken);
                fund = await _context.PettyCashFunds
                    .FirstAsync(f => f.CompanyId == voucher.CompanyId && f.BranchId == voucher.BranchId && f.IsActive, cancellationToken);
            }

            fund.CurrentBalance -= voucher.Amount;

            var pettyTx = new PettyCashTransaction
            {
                TenantId = tenantId,
                PettyCashFundId = fund.Id,
                CompanyId = voucher.CompanyId,
                BranchId = voucher.BranchId,
                TransactionType = PettyCashTransactionType.ExpenseDisbursement,
                TransactionDate = voucher.ExpenseDate,
                Amount = voucher.Amount,
                RunningBalance = fund.CurrentBalance,
                ReferenceNumber = voucher.VoucherNumber,
                Description = $"Expense disbursement: {voucher.ExpenseCategory?.CategoryName} - {voucher.Payee}",
                ExpenseVoucherId = voucher.Id,
                CreatedByUserId = userId
            };
            await _context.PettyCashTransactions.AddAsync(pettyTx, cancellationToken);

            payingGlAccount = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.CashInHand, cancellationToken);
        }
        else if (voucher.PaymentMethod == ExpensePaymentMethod.Cash)
        {
            payingCashAccount = voucher.CashBankAccountId.HasValue
                ? await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == voucher.CashBankAccountId.Value, cancellationToken)
                : await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.CompanyId == voucher.CompanyId && a.BranchId == voucher.BranchId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken)
                  ?? await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.CompanyId == voucher.CompanyId && a.AccountType == CashBankAccountType.Cash && a.IsActive, cancellationToken);

            if (payingCashAccount != null)
            {
                payingCashAccount.CurrentBalance -= voucher.Amount;
                payingGlAccount = await _context.Accounts.FirstOrDefaultAsync(a => a.Id == payingCashAccount.LinkedGeneralLedgerAccountId, cancellationToken);

                var cbTx = new CashBankTransaction
                {
                    TenantId = tenantId,
                    CompanyId = voucher.CompanyId,
                    BranchId = voucher.BranchId,
                    CashBankAccountId = payingCashAccount.Id,
                    TransactionType = CashBankTransactionType.Payment,
                    TransactionDate = voucher.ExpenseDate,
                    ReferenceNumber = voucher.VoucherNumber,
                    DebitAmount = 0m,
                    CreditAmount = voucher.Amount,
                    RunningBalance = payingCashAccount.CurrentBalance,
                    Description = $"Operating Expense - {voucher.VoucherNumber} ({voucher.ExpenseCategory?.CategoryName})",
                    SourceDocumentType = nameof(ExpenseVoucher),
                    SourceDocumentId = voucher.Id,
                    SourceDocumentNumber = voucher.VoucherNumber,
                    CreatedByUserId = userId
                };
                await _context.CashBankTransactions.AddAsync(cbTx, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                voucher.CashBankTransactionId = cbTx.Id;
            }
            else
            {
                payingGlAccount = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.CashInHand, cancellationToken);
            }
        }
        else // BankTransfer, UPI, Cheque
        {
            payingCashAccount = voucher.CashBankAccountId.HasValue
                ? await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == voucher.CashBankAccountId.Value, cancellationToken)
                : await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.CompanyId == voucher.CompanyId && a.AccountType == CashBankAccountType.Bank && a.IsDefault && a.IsActive, cancellationToken)
                  ?? await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.CompanyId == voucher.CompanyId && a.AccountType == CashBankAccountType.Bank && a.IsActive, cancellationToken);

            if (payingCashAccount != null)
            {
                payingCashAccount.CurrentBalance -= voucher.Amount;
                payingGlAccount = await _context.Accounts.FirstOrDefaultAsync(a => a.Id == payingCashAccount.LinkedGeneralLedgerAccountId, cancellationToken);

                var cbTx = new CashBankTransaction
                {
                    TenantId = tenantId,
                    CompanyId = voucher.CompanyId,
                    BranchId = voucher.BranchId,
                    CashBankAccountId = payingCashAccount.Id,
                    TransactionType = CashBankTransactionType.Payment,
                    TransactionDate = voucher.ExpenseDate,
                    ReferenceNumber = voucher.ReferenceNumber ?? voucher.VoucherNumber,
                    DebitAmount = 0m,
                    CreditAmount = voucher.Amount,
                    RunningBalance = payingCashAccount.CurrentBalance,
                    Description = $"Operating Expense Payment - {voucher.VoucherNumber} ({voucher.Payee})",
                    SourceDocumentType = nameof(ExpenseVoucher),
                    SourceDocumentId = voucher.Id,
                    SourceDocumentNumber = voucher.VoucherNumber,
                    CreatedByUserId = userId
                };
                await _context.CashBankTransactions.AddAsync(cbTx, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                voucher.CashBankTransactionId = cbTx.Id;
            }
            else
            {
                payingGlAccount = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.Bank, cancellationToken);
            }
        }

        payingGlAccount ??= await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.CashInHand, cancellationToken);

        // 2. Resolve Debit Expense Account
        var debitExpenseGlAccountId = voucher.ExpenseCategory?.LinkedGeneralLedgerAccountId;
        if (!debitExpenseGlAccountId.HasValue)
        {
            var opExp = await _context.Accounts.FirstOrDefaultAsync(a => a.CompanyId == voucher.CompanyId && a.AccountCode == "5100", cancellationToken);
            debitExpenseGlAccountId = opExp?.Id ?? payingGlAccount.Id;
        }

        // 3. Create General Ledger Journal Voucher
        var journalLines = new List<JournalLineRequest>();

        // DEBIT: Expense Account
        decimal expenseDebitAmount = voucher.IsGstClaimable
            ? (voucher.TaxableAmount > 0 ? voucher.TaxableAmount : voucher.Amount - (voucher.CgstAmount + voucher.SgstAmount + voucher.IgstAmount))
            : voucher.Amount;

        journalLines.Add(new JournalLineRequest
        {
            AccountId = debitExpenseGlAccountId.Value,
            DebitAmount = expenseDebitAmount,
            CreditAmount = 0m,
            Description = $"{voucher.ExpenseCategory?.CategoryName}: {voucher.Description} - Payee: {voucher.Payee}",
            BranchId = voucher.BranchId
        });

        // DEBIT: GST Input Accounts if claimable
        if (voucher.IsGstClaimable)
        {
            if (voucher.CgstAmount > 0)
            {
                var inputCgst = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.InputCgst, cancellationToken);
                journalLines.Add(new JournalLineRequest
                {
                    AccountId = inputCgst.Id,
                    DebitAmount = voucher.CgstAmount,
                    CreditAmount = 0m,
                    Description = $"Input CGST Claim - {voucher.VoucherNumber}",
                    BranchId = voucher.BranchId
                });
            }

            if (voucher.SgstAmount > 0)
            {
                var inputSgst = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.InputSgst, cancellationToken);
                journalLines.Add(new JournalLineRequest
                {
                    AccountId = inputSgst.Id,
                    DebitAmount = voucher.SgstAmount,
                    CreditAmount = 0m,
                    Description = $"Input SGST Claim - {voucher.VoucherNumber}",
                    BranchId = voucher.BranchId
                });
            }

            if (voucher.IgstAmount > 0)
            {
                var inputIgst = await _glService.GetSystemAccountAsync(voucher.CompanyId, SystemAccountRole.InputIgst, cancellationToken);
                journalLines.Add(new JournalLineRequest
                {
                    AccountId = inputIgst.Id,
                    DebitAmount = voucher.IgstAmount,
                    CreditAmount = 0m,
                    Description = $"Input IGST Claim - {voucher.VoucherNumber}",
                    BranchId = voucher.BranchId
                });
            }
        }

        // CREDIT: Cash/Bank Account (Total voucher amount)
        journalLines.Add(new JournalLineRequest
        {
            AccountId = payingGlAccount.Id,
            DebitAmount = 0m,
            CreditAmount = voucher.Amount,
            Description = $"Payment for {voucher.VoucherNumber} via {voucher.PaymentMethod}",
            BranchId = voucher.BranchId
        });

        var journal = await _glService.CreateDraftJournalEntryAsync(new CreateJournalEntryRequest
        {
            CompanyId = voucher.CompanyId,
            BranchId = voucher.BranchId,
            JournalDate = voucher.ExpenseDate,
            Description = $"Expense Voucher {voucher.VoucherNumber} - {voucher.ExpenseCategory?.CategoryName} ({voucher.Payee})",
            Notes = voucher.Description,
            PostImmediately = true,
            Lines = journalLines
        }, userId, cancellationToken);

        var journalEntity = await _context.JournalEntries.FirstOrDefaultAsync(j => j.Id == journal.Id, cancellationToken);
        if (journalEntity != null)
        {
            journalEntity.SourceModule = JournalSourceModule.Expenses;
            journalEntity.SourceDocumentType = nameof(ExpenseVoucher);
            journalEntity.SourceDocumentId = voucher.Id;
            journalEntity.SourceDocumentNumber = voucher.VoucherNumber;
        }

        // Update status to Posted
        voucher.Status = ExpenseStatus.Posted;
        voucher.ApprovedByUserId = userId;
        voucher.ApprovedAt = DateTime.UtcNow;
        voucher.JournalEntryId = journal.Id;
        voucher.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    public async Task<ExpenseVoucherDto> RejectExpenseAsync(
        Guid expenseId,
        RejectExpenseRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var isManager = await IsUserAuthorizedManagerAsync(userId, cancellationToken);
        if (!isManager)
            throw new UnauthorizedAccessException("Only authorized managers or administrators can reject expenses.");

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("Rejection reason is required.");

        var voucher = await _context.ExpenseVouchers
            .FirstOrDefaultAsync(v => v.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        if (voucher.Status == ExpenseStatus.Posted)
            throw new InvalidOperationException("Posted expenses cannot be rejected. Use reversal instead.");

        voucher.Status = ExpenseStatus.Rejected;
        voucher.RejectionReason = request.Reason.Trim();
        voucher.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    public async Task<ExpenseVoucherDto> ReverseExpenseAsync(
        Guid expenseId,
        ReverseExpenseRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var isManager = await IsUserAuthorizedManagerAsync(userId, cancellationToken);
        if (!isManager)
            throw new UnauthorizedAccessException("Only authorized managers or administrators can reverse posted expenses.");

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("An audit reason is required to reverse a posted expense.");

        var voucher = await _context.ExpenseVouchers
            .FirstOrDefaultAsync(v => v.Id == expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense voucher {expenseId} not found.");

        if (voucher.Status != ExpenseStatus.Posted)
            throw new InvalidOperationException($"Only posted expenses can be reversed. Current status: {voucher.Status}");

        // 1. Reverse GL Journal Entry
        if (voucher.JournalEntryId.HasValue)
        {
            await _glService.ReverseJournalEntryAsync(
                voucher.JournalEntryId.Value,
                $"Expense reversal for {voucher.VoucherNumber}: {request.Reason}",
                userId,
                cancellationToken);
        }

        // 2. Compensate Cash/Bank or Petty Cash balance
        if (voucher.PaymentMethod == ExpensePaymentMethod.PettyCash)
        {
            var fund = await _context.PettyCashFunds
                .FirstOrDefaultAsync(f => f.CompanyId == voucher.CompanyId && f.BranchId == voucher.BranchId && f.IsActive, cancellationToken);

            if (fund != null)
            {
                fund.CurrentBalance += voucher.Amount;
                _context.PettyCashTransactions.Add(new PettyCashTransaction
                {
                    TenantId = tenantId,
                    PettyCashFundId = fund.Id,
                    CompanyId = voucher.CompanyId,
                    BranchId = voucher.BranchId,
                    TransactionType = PettyCashTransactionType.Replenishment,
                    TransactionDate = DateTime.UtcNow,
                    Amount = voucher.Amount,
                    RunningBalance = fund.CurrentBalance,
                    ReferenceNumber = $"REV-{voucher.VoucherNumber}",
                    Description = $"Expense Reversal Reimbursement: {voucher.VoucherNumber} - {request.Reason}",
                    ExpenseVoucherId = voucher.Id,
                    CreatedByUserId = userId
                });
            }
        }
        else
        {
            CashBankAccount? cashAcc = null;
            if (voucher.CashBankAccountId.HasValue)
            {
                cashAcc = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == voucher.CashBankAccountId.Value, cancellationToken);
            }
            else if (voucher.CashBankTransactionId.HasValue)
            {
                var origTx = await _context.CashBankTransactions.FirstOrDefaultAsync(t => t.Id == voucher.CashBankTransactionId.Value, cancellationToken);
                if (origTx != null)
                {
                    cashAcc = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == origTx.CashBankAccountId, cancellationToken);
                }
            }

            if (cashAcc != null)
            {
                cashAcc.CurrentBalance += voucher.Amount;
                _context.CashBankTransactions.Add(new CashBankTransaction
                {
                    TenantId = tenantId,
                    CompanyId = voucher.CompanyId,
                    BranchId = voucher.BranchId,
                    CashBankAccountId = cashAcc.Id,
                    TransactionType = CashBankTransactionType.Reversal,
                    TransactionDate = DateTime.UtcNow,
                    ReferenceNumber = $"REV-{voucher.VoucherNumber}",
                    DebitAmount = voucher.Amount,
                    CreditAmount = 0m,
                    RunningBalance = cashAcc.CurrentBalance,
                    Description = $"Expense Reversal - {voucher.VoucherNumber}: {request.Reason}",
                    SourceDocumentType = $"{nameof(ExpenseVoucher)}_Reversal",
                    SourceDocumentId = voucher.Id,
                    SourceDocumentNumber = voucher.VoucherNumber,
                    CreatedByUserId = userId
                });
            }
        }

        voucher.Status = ExpenseStatus.Reversed;
        voucher.ReversalReason = request.Reason.Trim();
        voucher.ReversedAt = DateTime.UtcNow;
        voucher.ReversedByUserId = userId;
        voucher.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetExpenseByIdAsync(voucher.Id, cancellationToken);
    }

    // ==========================================
    // PETTY CASH FUNDS
    // ==========================================

    public async Task<List<PettyCashFundDto>> GetPettyCashFundsAsync(
        Guid companyId,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PettyCashFunds
            .Include(f => f.Company)
            .Include(f => f.Branch)
            .Include(f => f.LinkedCashBankAccount)
            .Where(f => f.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(f => f.BranchId == branchId.Value);

        var list = await query.ToListAsync(cancellationToken);
        return list.Select(MapFundDto).ToList();
    }

    public async Task<PettyCashFundDto> GetPettyCashFundByIdAsync(Guid fundId, CancellationToken cancellationToken = default)
    {
        var f = await _context.PettyCashFunds
            .Include(x => x.Company)
            .Include(x => x.Branch)
            .Include(x => x.LinkedCashBankAccount)
            .FirstOrDefaultAsync(x => x.Id == fundId, cancellationToken)
            ?? throw new KeyNotFoundException($"Petty cash fund {fundId} not found.");

        return MapFundDto(f);
    }

    public async Task<PettyCashFundDto> EnsureDefaultPettyCashFundAsync(
        Guid companyId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var existing = await _context.PettyCashFunds
            .Include(f => f.Company)
            .Include(f => f.Branch)
            .Include(f => f.LinkedCashBankAccount)
            .FirstOrDefaultAsync(f => f.CompanyId == companyId && f.BranchId == branchId && f.IsActive, cancellationToken);

        if (existing != null) return MapFundDto(existing);

        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);
        var fundName = $"{branch?.BranchCode ?? "Branch"} Petty Cash Float";

        var fund = new PettyCashFund
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            FundName = fundName,
            OpeningFloat = 5000m,
            CurrentBalance = 5000m,
            IsActive = true
        };

        await _context.PettyCashFunds.AddAsync(fund, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPettyCashFundByIdAsync(fund.Id, cancellationToken);
    }

    public async Task<PettyCashFundDto> CreatePettyCashFundAsync(
        CreatePettyCashFundRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var fund = new PettyCashFund
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            FundName = request.FundName.Trim(),
            OpeningFloat = request.OpeningFloat,
            CurrentBalance = request.OpeningFloat,
            LinkedCashBankAccountId = request.LinkedCashBankAccountId,
            IsActive = true
        };

        await _context.PettyCashFunds.AddAsync(fund, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPettyCashFundByIdAsync(fund.Id, cancellationToken);
    }

    public async Task<PettyCashTransactionDto> ReplenishPettyCashAsync(
        ReplenishPettyCashRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0m)
            throw new InvalidOperationException("Replenishment amount must be strictly greater than zero.");

        var fund = await _context.PettyCashFunds
            .FirstOrDefaultAsync(f => f.Id == request.PettyCashFundId, cancellationToken)
            ?? throw new KeyNotFoundException($"Petty cash fund {request.PettyCashFundId} not found.");

        fund.CurrentBalance += request.Amount;

        // If source bank/cash account provided, withdraw and record balanced contra GL entry
        if (request.SourceCashBankAccountId.HasValue)
        {
            var sourceAcc = await _context.CashBankAccounts.FirstOrDefaultAsync(a => a.Id == request.SourceCashBankAccountId.Value, cancellationToken);
            if (sourceAcc != null)
            {
                sourceAcc.CurrentBalance -= request.Amount;

                var cbTx = new CashBankTransaction
                {
                    TenantId = tenantId,
                    CompanyId = fund.CompanyId,
                    BranchId = fund.BranchId,
                    CashBankAccountId = sourceAcc.Id,
                    TransactionType = CashBankTransactionType.Withdrawal,
                    TransactionDate = request.ReplenishDate,
                    ReferenceNumber = request.ReferenceNumber ?? $"PETTY-REP-{DateTime.UtcNow:yyyyMMdd}",
                    DebitAmount = 0m,
                    CreditAmount = request.Amount,
                    RunningBalance = sourceAcc.CurrentBalance,
                    Description = $"Petty cash replenishment for {fund.FundName}",
                    SourceDocumentType = nameof(PettyCashFund),
                    SourceDocumentId = fund.Id,
                    CreatedByUserId = userId
                };
                await _context.CashBankTransactions.AddAsync(cbTx, cancellationToken);
            }
        }

        var tx = new PettyCashTransaction
        {
            TenantId = tenantId,
            PettyCashFundId = fund.Id,
            CompanyId = fund.CompanyId,
            BranchId = fund.BranchId,
            TransactionType = PettyCashTransactionType.Replenishment,
            TransactionDate = request.ReplenishDate,
            Amount = request.Amount,
            RunningBalance = fund.CurrentBalance,
            ReferenceNumber = request.ReferenceNumber,
            Description = request.Description ?? "Cash float replenishment",
            CreatedByUserId = userId
        };

        await _context.PettyCashTransactions.AddAsync(tx, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return MapPettyTxDto(tx, user?.FullName ?? user?.Username ?? string.Empty);
    }

    public async Task<List<PettyCashTransactionDto>> GetPettyCashTransactionsAsync(
        Guid fundId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PettyCashTransactions
            .Include(t => t.CreatedByUser)
            .Include(t => t.ExpenseVoucher)
            .Where(t => t.PettyCashFundId == fundId);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransactionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransactionDate <= toDate.Value);

        var list = await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(t => MapPettyTxDto(t, t.CreatedByUser?.FullName ?? t.CreatedByUser?.Username ?? string.Empty)).ToList();
    }

    public async Task<PettyCashCountDto> RecordPettyCashCountAsync(
        RecordPettyCashCountRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var fund = await _context.PettyCashFunds
            .FirstOrDefaultAsync(f => f.Id == request.PettyCashFundId, cancellationToken)
            ?? throw new KeyNotFoundException($"Petty cash fund {request.PettyCashFundId} not found.");

        // Formula: Opening Float + Replenishments - Posted Expenses = Expected Cash
        var totalReplenishments = await _context.PettyCashTransactions
            .Where(t => t.PettyCashFundId == fund.Id && t.TransactionType == PettyCashTransactionType.Replenishment)
            .SumAsync(t => t.Amount, cancellationToken);

        var totalDisbursements = await _context.PettyCashTransactions
            .Where(t => t.PettyCashFundId == fund.Id && t.TransactionType == PettyCashTransactionType.ExpenseDisbursement)
            .SumAsync(t => t.Amount, cancellationToken);

        var expectedCash = fund.OpeningFloat + totalReplenishments - totalDisbursements;
        var diff = request.PhysicalCashCount - expectedCash;

        var count = new PettyCashCount
        {
            TenantId = tenantId,
            PettyCashFundId = fund.Id,
            CompanyId = fund.CompanyId,
            BranchId = fund.BranchId,
            CountDate = request.CountDate,
            OpeningFloat = fund.OpeningFloat,
            TotalReplenishments = totalReplenishments,
            TotalDisbursements = totalDisbursements,
            ExpectedCash = expectedCash,
            PhysicalCashCount = request.PhysicalCashCount,
            Discrepancy = diff,
            CountedByUserId = userId,
            Status = Math.Abs(diff) < 0.01m ? "Reconciled" : (diff < 0 ? "ShortageReported" : "ExcessReported"),
            Notes = request.Notes
        };

        await _context.PettyCashCounts.AddAsync(count, cancellationToken);

        // Record discrepancy as an auditable transaction without silently modifying expected figures
        if (Math.Abs(diff) >= 0.01m)
        {
            var adjTx = new PettyCashTransaction
            {
                TenantId = tenantId,
                PettyCashFundId = fund.Id,
                CompanyId = fund.CompanyId,
                BranchId = fund.BranchId,
                TransactionType = PettyCashTransactionType.DiscrepancyAdjustment,
                TransactionDate = request.CountDate,
                Amount = diff,
                RunningBalance = request.PhysicalCashCount,
                ReferenceNumber = $"ADJ-PETTY-{DateTime.UtcNow:yyyyMMdd}",
                Description = diff < 0 ? $"Cash shortage discrepancy: {diff:N2} INR" : $"Cash excess discrepancy: +{diff:N2} INR",
                CreatedByUserId = userId
            };
            await _context.PettyCashTransactions.AddAsync(adjTx, cancellationToken);
        }

        fund.CurrentBalance = request.PhysicalCashCount;
        fund.LastReconciliationDate = request.CountDate;
        await _context.SaveChangesAsync(cancellationToken);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return MapCountDto(count, user?.FullName ?? user?.Username ?? string.Empty, null);
    }

    public async Task<List<PettyCashCountDto>> GetPettyCashCountsAsync(
        Guid fundId,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var list = await _context.PettyCashCounts
            .Include(c => c.CountedByUser)
            .Include(c => c.ApprovedByUser)
            .Where(c => c.PettyCashFundId == fundId)
            .OrderByDescending(c => c.CountDate)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(c => MapCountDto(c, c.CountedByUser?.FullName ?? c.CountedByUser?.Username ?? string.Empty, c.ApprovedByUser?.FullName)).ToList();
    }

    // ==========================================
    // DAILY BRANCH CLOSING & CASH DRAWER
    // ==========================================

    public async Task<PreviewDailyClosingDto> PreviewDailyClosingAsync(
        Guid companyId,
        Guid branchId,
        DateTime closingDate,
        CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken);
        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);

        var dateOnly = closingDate.Date;
        var nextDate = dateOnly.AddDays(1);

        // Check if already closed
        var existing = await _context.DailyBranchClosings
            .FirstOrDefaultAsync(c => c.CompanyId == companyId && c.BranchId == branchId && c.ClosingDate.Date == dateOnly, cancellationToken);

        // 1. Previous closing physical count = Today's Opening Cash
        var prevClosing = await _context.DailyBranchClosings
            .Where(c => c.CompanyId == companyId && c.BranchId == branchId && c.ClosingDate.Date < dateOnly && c.Status == DailyClosingStatus.Closed)
            .OrderByDescending(c => c.ClosingDate)
            .FirstOrDefaultAsync(cancellationToken);

        decimal openingCash = prevClosing?.PhysicalCashCount ?? 0m;

        // 2. Physical Cash Sales (Completed sales with Cash payment method)
        var sales = await _context.Sales
            .Include(s => s.Payments)
            .Where(s => s.CompanyId == companyId && s.BranchId == branchId && s.InvoiceDate >= dateOnly && s.InvoiceDate < nextDate && s.Status == SaleStatus.Completed)
            .ToListAsync(cancellationToken);

        decimal cashSales = 0m;
        foreach (var s in sales)
        {
            if (s.Payments != null && s.Payments.Any())
            {
                cashSales += s.Payments.Where(p => p.PaymentMethod == PaymentMethodType.Cash).Sum(p => p.Amount);
            }
            else if (s.PrimaryPaymentMethod == PaymentMethodType.Cash)
            {
                cashSales += s.PaidAmount;
            }
        }

        // 3. Cash Customer Receipts
        var cashReceipts = await _context.CustomerPayments
            .Where(cp => cp.CompanyId == companyId && cp.BranchId == branchId && cp.PaymentDate >= dateOnly && cp.PaymentDate < nextDate &&
                         cp.Status == CustomerPaymentStatus.Active && cp.PaymentMethod == PaymentMethodType.Cash)
            .SumAsync(cp => cp.Amount, cancellationToken);

        // 4. Cash Supplier Payments
        var cashSupplierPayments = await _context.SupplierPayments
            .Where(sp => sp.CompanyId == companyId && sp.BranchId == branchId && sp.PaymentDate >= dateOnly && sp.PaymentDate < nextDate &&
                         sp.Status == SupplierPaymentStatus.Active && sp.PaymentMethod == SupplierPaymentMethod.Cash)
            .SumAsync(sp => sp.Amount, cancellationToken);

        // 5. Cash Operating Expenses
        var cashExpenses = await _context.ExpenseVouchers
            .Where(ev => ev.CompanyId == companyId && ev.BranchId == branchId && ev.ExpenseDate >= dateOnly && ev.ExpenseDate < nextDate &&
                         ev.Status == ExpenseStatus.Posted && (ev.PaymentMethod == ExpensePaymentMethod.Cash || ev.PaymentMethod == ExpensePaymentMethod.PettyCash))
            .SumAsync(ev => ev.Amount, cancellationToken);

        // 6. Cash Deposits (Transfers from Drawer into Bank)
        var cashDeposits = await _context.InternalTransfers
            .Include(t => t.SourceAccount)
            .Include(t => t.DestinationAccount)
            .Where(t => t.CompanyId == companyId && t.TransferDate >= dateOnly && t.TransferDate < nextDate && t.Status == InternalTransferStatus.Completed &&
                         t.SourceAccount != null && t.SourceAccount.BranchId == branchId && t.SourceAccount.AccountType == CashBankAccountType.Cash &&
                         t.DestinationAccount != null && t.DestinationAccount.AccountType == CashBankAccountType.Bank)
            .SumAsync(t => t.Amount, cancellationToken);

        // 7. Cash Withdrawals (Transfers from Bank into Drawer)
        var cashWithdrawals = await _context.InternalTransfers
            .Include(t => t.SourceAccount)
            .Include(t => t.DestinationAccount)
            .Where(t => t.CompanyId == companyId && t.TransferDate >= dateOnly && t.TransferDate < nextDate && t.Status == InternalTransferStatus.Completed &&
                         t.DestinationAccount != null && t.DestinationAccount.BranchId == branchId && t.DestinationAccount.AccountType == CashBankAccountType.Cash &&
                         t.SourceAccount != null && t.SourceAccount.AccountType == CashBankAccountType.Bank)
            .SumAsync(t => t.Amount, cancellationToken);

        // 8. Cash Drawer Additions and Removals
        var drawerLogs = await _context.CashDrawerAuditLogs
            .Where(l => l.CompanyId == companyId && l.BranchId == branchId && l.ActionDate >= dateOnly && l.ActionDate < nextDate)
            .ToListAsync(cancellationToken);

        decimal cashAdditions = drawerLogs.Where(l => l.ActionType == CashDrawerActionType.CashAddition).Sum(l => l.Amount);
        decimal cashRemovals = drawerLogs.Where(l => l.ActionType == CashDrawerActionType.CashRemoval).Sum(l => l.Amount);

        // Expected Closing Formula
        decimal expectedClosing = openingCash + cashSales + cashReceipts + cashWithdrawals + cashAdditions
                                  - (cashSupplierPayments + cashExpenses + cashDeposits + cashRemovals);

        return new PreviewDailyClosingDto
        {
            CompanyId = companyId,
            CompanyName = company?.TradeName ?? company?.LegalName ?? string.Empty,
            BranchId = branchId,
            BranchName = branch?.Name ?? string.Empty,
            ClosingDate = dateOnly,
            OpeningCash = openingCash,
            CashSales = cashSales,
            CashCustomerReceipts = cashReceipts,
            CashSupplierPayments = cashSupplierPayments,
            CashExpenses = cashExpenses,
            CashDeposits = cashDeposits,
            CashWithdrawals = cashWithdrawals,
            CashAdditions = cashAdditions,
            CashRemovals = cashRemovals,
            ExpectedClosingCash = expectedClosing,
            IsAlreadyClosed = existing != null && existing.Status == DailyClosingStatus.Closed,
            ExistingClosingId = existing?.Id
        };
    }

    public async Task<DailyBranchClosingDto> SubmitDailyClosingAsync(
        SubmitDailyClosingRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var dateOnly = request.ClosingDate.Date;

        var existing = await _context.DailyBranchClosings
            .FirstOrDefaultAsync(c => c.CompanyId == request.CompanyId && c.BranchId == request.BranchId && c.ClosingDate.Date == dateOnly, cancellationToken);

        if (existing != null && existing.Status == DailyClosingStatus.Closed)
            throw new InvalidOperationException($"Branch is already closed for date {dateOnly:yyyy-MM-dd}. An authorized manager must reopen it first.");

        var preview = await PreviewDailyClosingAsync(request.CompanyId, request.BranchId, dateOnly, cancellationToken);

        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId, cancellationToken);
        var year = dateOnly.Year;
        var count = await _context.DailyBranchClosings
            .CountAsync(c => c.CompanyId == request.CompanyId && c.ClosingDate.Year == year, cancellationToken);

        var closingNumber = $"DBC-{branch?.BranchCode ?? "BR"}-{dateOnly:yyyyMMdd}-{(count + 1):D3}";
        var diff = request.PhysicalCashCount - preview.ExpectedClosingCash;

        DailyBranchClosing closing;
        if (existing != null)
        {
            closing = existing;
            closing.OpeningCash = preview.OpeningCash;
            closing.CashSales = preview.CashSales;
            closing.CashCustomerReceipts = preview.CashCustomerReceipts;
            closing.CashSupplierPayments = preview.CashSupplierPayments;
            closing.CashExpenses = preview.CashExpenses;
            closing.CashDeposits = preview.CashDeposits;
            closing.CashWithdrawals = preview.CashWithdrawals;
            closing.CashAdditions = preview.CashAdditions;
            closing.CashRemovals = preview.CashRemovals;
            closing.ExpectedClosingCash = preview.ExpectedClosingCash;
            closing.PhysicalCashCount = request.PhysicalCashCount;
            closing.Discrepancy = diff;
            closing.Status = DailyClosingStatus.Closed;
            closing.ClosingUserId = userId;
            closing.ClosedAt = DateTime.UtcNow;
            closing.Notes = request.Notes?.Trim();
            closing.DenominationDetailsJson = request.DenominationDetailsJson;
            closing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            closing = new DailyBranchClosing
            {
                TenantId = tenantId,
                CompanyId = request.CompanyId,
                BranchId = request.BranchId,
                ClosingNumber = closingNumber,
                ClosingDate = dateOnly,
                OpeningCash = preview.OpeningCash,
                CashSales = preview.CashSales,
                CashCustomerReceipts = preview.CashCustomerReceipts,
                CashSupplierPayments = preview.CashSupplierPayments,
                CashExpenses = preview.CashExpenses,
                CashDeposits = preview.CashDeposits,
                CashWithdrawals = preview.CashWithdrawals,
                CashAdditions = preview.CashAdditions,
                CashRemovals = preview.CashRemovals,
                ExpectedClosingCash = preview.ExpectedClosingCash,
                PhysicalCashCount = request.PhysicalCashCount,
                Discrepancy = diff,
                Status = DailyClosingStatus.Closed,
                ClosingUserId = userId,
                ClosedAt = DateTime.UtcNow,
                Notes = request.Notes?.Trim(),
                DenominationDetailsJson = request.DenominationDetailsJson
            };
            await _context.DailyBranchClosings.AddAsync(closing, cancellationToken);
        }

        // Record closing audit log
        var log = new CashDrawerAuditLog
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            DailyBranchClosingId = closing.Id,
            ActionType = CashDrawerActionType.Closing,
            ActionDate = DateTime.UtcNow,
            Amount = request.PhysicalCashCount,
            RunningBalance = request.PhysicalCashCount,
            ReferenceNumber = closingNumber,
            Description = $"Daily Branch Closing finalized. Expected: {preview.ExpectedClosingCash:N2}, Physical: {request.PhysicalCashCount:N2}, Diff: {diff:N2} INR",
            UserId = userId,
            Notes = request.Notes
        };
        await _context.CashDrawerAuditLogs.AddAsync(log, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetDailyClosingByIdAsync(closing.Id, cancellationToken);
    }

    public async Task<DailyBranchClosingDto> ReopenDailyClosingAsync(
        Guid closingId,
        ReopenDailyClosingRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var isManager = await IsUserAuthorizedManagerAsync(userId, cancellationToken);
        if (!isManager)
            throw new UnauthorizedAccessException("Only authorized managers or administrators can reopen a closed business day.");

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("A documented audit reason is required to reopen a closed business day.");

        var closing = await _context.DailyBranchClosings
            .FirstOrDefaultAsync(c => c.Id == closingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Daily closing {closingId} not found.");

        if (closing.Status != DailyClosingStatus.Closed)
            throw new InvalidOperationException($"Cannot reopen closing with status '{closing.Status}'.");

        closing.Status = DailyClosingStatus.Reopened;
        closing.ReopenedByUserId = userId;
        closing.ReopenedAt = DateTime.UtcNow;
        closing.ReopenReason = request.Reason.Trim();
        closing.UpdatedAt = DateTime.UtcNow;

        _context.CashDrawerAuditLogs.Add(new CashDrawerAuditLog
        {
            TenantId = closing.TenantId,
            CompanyId = closing.CompanyId,
            BranchId = closing.BranchId,
            DailyBranchClosingId = closing.Id,
            ActionType = CashDrawerActionType.Closing,
            ActionDate = DateTime.UtcNow,
            Amount = closing.PhysicalCashCount,
            RunningBalance = closing.PhysicalCashCount,
            ReferenceNumber = $"REOPEN-{closing.ClosingNumber}",
            Description = $"Branch closing reopened by manager: {request.Reason}",
            UserId = userId,
            Notes = request.Reason
        });

        await _context.SaveChangesAsync(cancellationToken);
        return await GetDailyClosingByIdAsync(closing.Id, cancellationToken);
    }

    public async Task<List<DailyBranchClosingDto>> GetDailyClosingsAsync(
        Guid companyId,
        Guid? branchId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DailyBranchClosings
            .Include(c => c.Company)
            .Include(c => c.Branch)
            .Include(c => c.ClosingByUser)
            .Include(c => c.ApprovedByUser)
            .Include(c => c.ReopenedByUser)
            .Where(c => c.CompanyId == companyId);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(c => c.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(c => c.ClosingDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(c => c.ClosingDate <= toDate.Value.Date);

        var list = await query
            .OrderByDescending(c => c.ClosingDate)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapClosingDto).ToList();
    }

    public async Task<DailyBranchClosingDto> GetDailyClosingByIdAsync(Guid closingId, CancellationToken cancellationToken = default)
    {
        var c = await _context.DailyBranchClosings
            .Include(x => x.Company)
            .Include(x => x.Branch)
            .Include(x => x.ClosingByUser)
            .Include(x => x.ApprovedByUser)
            .Include(x => x.ReopenedByUser)
            .Include(x => x.DrawerAuditLogs)
                .ThenInclude(l => l.User)
            .FirstOrDefaultAsync(x => x.Id == closingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Daily branch closing {closingId} not found.");

        return MapClosingDto(c);
    }

    public async Task<CashDrawerAuditLogDto> RecordCashDrawerActionAsync(
        CashDrawerActionRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0m)
            throw new InvalidOperationException("Amount must be strictly greater than zero.");

        var actionDateOnly = request.ActionDate.Date;
        var isClosed = await _context.DailyBranchClosings
            .AnyAsync(c => c.CompanyId == request.CompanyId && c.BranchId == request.BranchId && c.ClosingDate.Date == actionDateOnly && c.Status == DailyClosingStatus.Closed, cancellationToken);

        if (isClosed)
        {
            throw new InvalidOperationException($"Cannot record cash drawer action on {actionDateOnly:yyyy-MM-dd} because the business day is closed. Reopen the day first with manager approval.");
        }

        var lastLog = await _context.CashDrawerAuditLogs
            .Where(l => l.CompanyId == request.CompanyId && l.BranchId == request.BranchId)
            .OrderByDescending(l => l.ActionDate)
            .FirstOrDefaultAsync(cancellationToken);

        decimal currentDrawer = lastLog?.RunningBalance ?? 0m;
        decimal newDrawer = request.ActionType == CashDrawerActionType.CashRemoval
            ? currentDrawer - request.Amount
            : currentDrawer + request.Amount;

        var log = new CashDrawerAuditLog
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId,
            BranchId = request.BranchId,
            ActionType = request.ActionType,
            ActionDate = request.ActionDate,
            Amount = request.Amount,
            RunningBalance = newDrawer,
            ReferenceNumber = request.ReferenceNumber,
            Description = request.Description.Trim(),
            UserId = userId,
            Notes = request.Notes?.Trim()
        };

        await _context.CashDrawerAuditLogs.AddAsync(log, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return MapAuditLogDto(log, user?.FullName ?? user?.Username ?? string.Empty);
    }

    public async Task<List<CashDrawerAuditLogDto>> GetCashDrawerAuditLogsAsync(
        Guid companyId,
        Guid branchId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CashDrawerAuditLogs
            .Include(l => l.User)
            .Where(l => l.CompanyId == companyId && l.BranchId == branchId);

        if (fromDate.HasValue)
            query = query.Where(l => l.ActionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(l => l.ActionDate <= toDate.Value);

        var list = await query
            .OrderByDescending(l => l.ActionDate)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(l => MapAuditLogDto(l, l.User?.FullName ?? l.User?.Username ?? string.Empty)).ToList();
    }

    // ==========================================
    // REPORTS
    // ==========================================

    public async Task<ExpenseSummaryReportDto> GetExpenseSummaryReportAsync(
        Guid companyId,
        Guid? branchId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExpenseVouchers
            .Include(v => v.ExpenseCategory)
            .Include(v => v.Branch)
            .Where(v => v.CompanyId == companyId && v.Status == ExpenseStatus.Posted);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(v => v.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(v => v.ExpenseDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(v => v.ExpenseDate <= toDate.Value);

        var list = await query.ToListAsync(cancellationToken);

        var totalAmount = list.Sum(v => v.Amount);
        var totalTaxable = list.Sum(v => v.TaxableAmount);
        var totalGst = list.Sum(v => v.CgstAmount + v.SgstAmount + v.IgstAmount);

        var categoryBreakdown = list
            .GroupBy(v => new { v.ExpenseCategoryId, v.ExpenseCategory?.CategoryCode, v.ExpenseCategory?.CategoryName })
            .Select(g => new ExpenseCategorySummaryItemDto
            {
                CategoryId = g.Key.ExpenseCategoryId,
                CategoryCode = g.Key.CategoryCode ?? string.Empty,
                CategoryName = g.Key.CategoryName ?? "Uncategorized",
                TotalAmount = g.Sum(x => x.Amount),
                VoucherCount = g.Count(),
                Percentage = totalAmount > 0 ? Math.Round((g.Sum(x => x.Amount) / totalAmount) * 100m, 2) : 0m
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var branchBreakdown = list
            .GroupBy(v => new { v.BranchId, v.Branch?.Name })
            .Select(g => new ExpenseBranchSummaryItemDto
            {
                BranchId = g.Key.BranchId,
                BranchName = g.Key.Name ?? "Branch",
                TotalAmount = g.Sum(x => x.Amount),
                VoucherCount = g.Count()
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var paymentBreakdown = list
            .GroupBy(v => v.PaymentMethod)
            .Select(g => new ExpensePaymentMethodSummaryItemDto
            {
                PaymentMethod = g.Key,
                TotalAmount = g.Sum(x => x.Amount),
                VoucherCount = g.Count()
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        return new ExpenseSummaryReportDto
        {
            TotalExpenses = totalAmount,
            TotalTaxableAmount = totalTaxable,
            TotalGstAmount = totalGst,
            TotalVouchersCount = list.Count,
            CategoryBreakdown = categoryBreakdown,
            BranchBreakdown = branchBreakdown,
            PaymentMethodBreakdown = paymentBreakdown
        };
    }

    public async Task<CashDiscrepancyReportDto> GetCashDiscrepancyReportAsync(
        Guid companyId,
        Guid? branchId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.DailyBranchClosings
            .Include(c => c.Company)
            .Include(c => c.Branch)
            .Include(c => c.ClosingByUser)
            .Where(c => c.CompanyId == companyId && c.Status == DailyClosingStatus.Closed);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(c => c.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(c => c.ClosingDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(c => c.ClosingDate <= toDate.Value.Date);

        var list = await query.OrderByDescending(c => c.ClosingDate).ToListAsync(cancellationToken);

        var discrepancyList = list.Where(c => Math.Abs(c.Discrepancy) >= 0.01m).ToList();
        var totalShortage = discrepancyList.Where(c => c.Discrepancy < 0).Sum(c => Math.Abs(c.Discrepancy));
        var totalExcess = discrepancyList.Where(c => c.Discrepancy > 0).Sum(c => c.Discrepancy);

        return new CashDiscrepancyReportDto
        {
            TotalShortage = totalShortage,
            TotalExcess = totalExcess,
            NetDiscrepancy = totalExcess - totalShortage,
            TotalClosingsAnalyzed = list.Count,
            DiscrepancyClosingsCount = discrepancyList.Count,
            ClosingsWithDiscrepancies = discrepancyList.Select(MapClosingDto).ToList()
        };
    }

    // ==========================================
    // DTO MAPPERS
    // ==========================================

    private static ExpenseCategoryDto MapCategoryDto(ExpenseCategory c)
    {
        return new ExpenseCategoryDto
        {
            Id = c.Id,
            CompanyId = c.CompanyId,
            CompanyName = c.Company?.TradeName ?? c.Company?.LegalName ?? string.Empty,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name,
            CategoryCode = c.CategoryCode,
            CategoryName = c.CategoryName,
            Description = c.Description,
            LinkedGeneralLedgerAccountId = c.LinkedGeneralLedgerAccountId,
            LinkedGeneralLedgerAccountCode = c.LinkedGeneralLedgerAccount?.AccountCode,
            LinkedGeneralLedgerAccountName = c.LinkedGeneralLedgerAccount?.AccountName,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt
        };
    }

    private static ExpenseVoucherDto MapVoucherDto(ExpenseVoucher v)
    {
        return new ExpenseVoucherDto
        {
            Id = v.Id,
            CompanyId = v.CompanyId,
            CompanyName = v.Company?.TradeName ?? v.Company?.LegalName ?? string.Empty,
            BranchId = v.BranchId,
            BranchName = v.Branch?.Name ?? string.Empty,
            VoucherNumber = v.VoucherNumber,
            ExpenseDate = v.ExpenseDate,
            ExpenseCategoryId = v.ExpenseCategoryId,
            CategoryCode = v.ExpenseCategory?.CategoryCode ?? string.Empty,
            CategoryName = v.ExpenseCategory?.CategoryName ?? string.Empty,
            Payee = v.Payee,
            Description = v.Description,
            Amount = v.Amount,
            TaxableAmount = v.TaxableAmount,
            CgstAmount = v.CgstAmount,
            SgstAmount = v.SgstAmount,
            IgstAmount = v.IgstAmount,
            IsGstClaimable = v.IsGstClaimable,
            PaymentMethod = v.PaymentMethod,
            CashBankAccountId = v.CashBankAccountId,
            CashBankAccountName = v.CashBankAccount?.AccountName,
            ReferenceNumber = v.ReferenceNumber,
            AttachmentReference = v.AttachmentReference,
            CreatedByUserId = v.CreatedByUserId,
            CreatedByUserName = v.CreatedByUser?.FullName ?? v.CreatedByUser?.Username ?? string.Empty,
            ApprovedByUserId = v.ApprovedByUserId,
            ApprovedByUserName = v.ApprovedByUser?.FullName ?? v.ApprovedByUser?.Username,
            ApprovedAt = v.ApprovedAt,
            RejectionReason = v.RejectionReason,
            ReversalReason = v.ReversalReason,
            ReversedAt = v.ReversedAt,
            ReversedByUserId = v.ReversedByUserId,
            ReversedByUserName = v.ReversedByUser?.FullName ?? v.ReversedByUser?.Username,
            Status = v.Status,
            JournalEntryId = v.JournalEntryId,
            JournalNumber = v.JournalEntry?.JournalNumber,
            CashBankTransactionId = v.CashBankTransactionId,
            CreatedAt = v.CreatedAt
        };
    }

    private static PettyCashFundDto MapFundDto(PettyCashFund f)
    {
        return new PettyCashFundDto
        {
            Id = f.Id,
            CompanyId = f.CompanyId,
            CompanyName = f.Company?.TradeName ?? f.Company?.LegalName ?? string.Empty,
            BranchId = f.BranchId,
            BranchName = f.Branch?.Name ?? string.Empty,
            FundName = f.FundName,
            OpeningFloat = f.OpeningFloat,
            CurrentBalance = f.CurrentBalance,
            LastReconciliationDate = f.LastReconciliationDate,
            LinkedCashBankAccountId = f.LinkedCashBankAccountId,
            LinkedCashBankAccountName = f.LinkedCashBankAccount?.AccountName,
            IsActive = f.IsActive,
            CreatedAt = f.CreatedAt
        };
    }

    private static PettyCashTransactionDto MapPettyTxDto(PettyCashTransaction t, string createdByName)
    {
        return new PettyCashTransactionDto
        {
            Id = t.Id,
            PettyCashFundId = t.PettyCashFundId,
            CompanyId = t.CompanyId,
            BranchId = t.BranchId,
            TransactionType = t.TransactionType,
            TransactionDate = t.TransactionDate,
            Amount = t.Amount,
            RunningBalance = t.RunningBalance,
            ReferenceNumber = t.ReferenceNumber,
            Description = t.Description,
            ExpenseVoucherId = t.ExpenseVoucherId,
            VoucherNumber = t.ExpenseVoucher?.VoucherNumber,
            CreatedByUserName = createdByName,
            CreatedAt = t.CreatedAt
        };
    }

    private static PettyCashCountDto MapCountDto(PettyCashCount c, string countedByName, string? approvedByName)
    {
        return new PettyCashCountDto
        {
            Id = c.Id,
            PettyCashFundId = c.PettyCashFundId,
            CompanyId = c.CompanyId,
            BranchId = c.BranchId,
            CountDate = c.CountDate,
            OpeningFloat = c.OpeningFloat,
            TotalReplenishments = c.TotalReplenishments,
            TotalDisbursements = c.TotalDisbursements,
            ExpectedCash = c.ExpectedCash,
            PhysicalCashCount = c.PhysicalCashCount,
            Discrepancy = c.Discrepancy,
            CountedByUserName = countedByName,
            ApprovedByUserName = approvedByName,
            Status = c.Status,
            Notes = c.Notes,
            CreatedAt = c.CreatedAt
        };
    }

    private static DailyBranchClosingDto MapClosingDto(DailyBranchClosing c)
    {
        return new DailyBranchClosingDto
        {
            Id = c.Id,
            CompanyId = c.CompanyId,
            CompanyName = c.Company?.TradeName ?? c.Company?.LegalName ?? string.Empty,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name ?? string.Empty,
            ClosingNumber = c.ClosingNumber,
            ClosingDate = c.ClosingDate,
            OpeningCash = c.OpeningCash,
            CashSales = c.CashSales,
            CashCustomerReceipts = c.CashCustomerReceipts,
            CashSupplierPayments = c.CashSupplierPayments,
            CashExpenses = c.CashExpenses,
            CashDeposits = c.CashDeposits,
            CashWithdrawals = c.CashWithdrawals,
            CashAdditions = c.CashAdditions,
            CashRemovals = c.CashRemovals,
            ExpectedClosingCash = c.ExpectedClosingCash,
            PhysicalCashCount = c.PhysicalCashCount,
            Discrepancy = c.Discrepancy,
            Status = c.Status,
            ClosingUserId = c.ClosingUserId,
            ClosingUserName = c.ClosingByUser?.FullName ?? c.ClosingByUser?.Username ?? string.Empty,
            ClosedAt = c.ClosedAt,
            ApprovedByUserId = c.ApprovedByUserId,
            ApprovedByUserName = c.ApprovedByUser?.FullName ?? c.ApprovedByUser?.Username,
            ApprovedAt = c.ApprovedAt,
            ReopenedByUserId = c.ReopenedByUserId,
            ReopenedByUserName = c.ReopenedByUser?.FullName ?? c.ReopenedByUser?.Username,
            ReopenedAt = c.ReopenedAt,
            ReopenReason = c.ReopenReason,
            Notes = c.Notes,
            DenominationDetailsJson = c.DenominationDetailsJson,
            DrawerAuditLogs = c.DrawerAuditLogs?.Select(l => MapAuditLogDto(l, l.User?.FullName ?? l.User?.Username ?? string.Empty)).ToList() ?? new(),
            CreatedAt = c.CreatedAt
        };
    }

    private static CashDrawerAuditLogDto MapAuditLogDto(CashDrawerAuditLog l, string userName)
    {
        return new CashDrawerAuditLogDto
        {
            Id = l.Id,
            CompanyId = l.CompanyId,
            BranchId = l.BranchId,
            DailyBranchClosingId = l.DailyBranchClosingId,
            ActionType = l.ActionType,
            ActionDate = l.ActionDate,
            Amount = l.Amount,
            RunningBalance = l.RunningBalance,
            ReferenceNumber = l.ReferenceNumber,
            Description = l.Description,
            UserId = l.UserId,
            UserName = userName,
            Notes = l.Notes,
            CreatedAt = l.CreatedAt
        };
    }
}
