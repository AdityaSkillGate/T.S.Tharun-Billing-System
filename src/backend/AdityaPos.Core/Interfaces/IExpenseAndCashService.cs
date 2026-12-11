using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IExpenseAndCashService
{
    // Expense Categories
    Task<List<ExpenseCategoryDto>> GetCategoriesAsync(Guid companyId, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ExpenseCategoryDto> GetCategoryByIdAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<ExpenseCategoryDto> CreateCategoryAsync(CreateExpenseCategoryRequest request, CancellationToken cancellationToken = default);
    Task<ExpenseCategoryDto> UpdateCategoryAsync(Guid categoryId, UpdateExpenseCategoryRequest request, CancellationToken cancellationToken = default);
    Task<int> EnsureDefaultCategoriesAsync(Guid companyId, Guid? branchId = null, CancellationToken cancellationToken = default);

    // Expense Vouchers
    Task<List<ExpenseVoucherDto>> GetExpensesAsync(Guid companyId, Guid? branchId = null, Guid? categoryId = null, ExpenseStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> GetExpenseByIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> CreateExpenseAsync(CreateExpenseVoucherRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> UpdateExpenseAsync(Guid expenseId, UpdateExpenseVoucherRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> SubmitExpenseAsync(Guid expenseId, Guid userId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> ApproveAndPostExpenseAsync(Guid expenseId, Guid userId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> RejectExpenseAsync(Guid expenseId, RejectExpenseRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<ExpenseVoucherDto> ReverseExpenseAsync(Guid expenseId, ReverseExpenseRequest request, Guid userId, CancellationToken cancellationToken = default);

    // Petty Cash Funds
    Task<List<PettyCashFundDto>> GetPettyCashFundsAsync(Guid companyId, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<PettyCashFundDto> GetPettyCashFundByIdAsync(Guid fundId, CancellationToken cancellationToken = default);
    Task<PettyCashFundDto> EnsureDefaultPettyCashFundAsync(Guid companyId, Guid branchId, CancellationToken cancellationToken = default);
    Task<PettyCashFundDto> CreatePettyCashFundAsync(CreatePettyCashFundRequest request, CancellationToken cancellationToken = default);
    Task<PettyCashTransactionDto> ReplenishPettyCashAsync(ReplenishPettyCashRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<PettyCashTransactionDto>> GetPettyCashTransactionsAsync(Guid fundId, DateTime? fromDate = null, DateTime? toDate = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<PettyCashCountDto> RecordPettyCashCountAsync(RecordPettyCashCountRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<PettyCashCountDto>> GetPettyCashCountsAsync(Guid fundId, int limit = 50, CancellationToken cancellationToken = default);

    // Daily Branch Closing & Cash Drawer Controls
    Task<PreviewDailyClosingDto> PreviewDailyClosingAsync(Guid companyId, Guid branchId, DateTime closingDate, CancellationToken cancellationToken = default);
    Task<DailyBranchClosingDto> SubmitDailyClosingAsync(SubmitDailyClosingRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<DailyBranchClosingDto> ReopenDailyClosingAsync(Guid closingId, ReopenDailyClosingRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<DailyBranchClosingDto>> GetDailyClosingsAsync(Guid companyId, Guid? branchId = null, DateTime? fromDate = null, DateTime? toDate = null, int limit = 50, CancellationToken cancellationToken = default);
    Task<DailyBranchClosingDto> GetDailyClosingByIdAsync(Guid closingId, CancellationToken cancellationToken = default);
    Task<CashDrawerAuditLogDto> RecordCashDrawerActionAsync(CashDrawerActionRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<CashDrawerAuditLogDto>> GetCashDrawerAuditLogsAsync(Guid companyId, Guid branchId, DateTime? fromDate = null, DateTime? toDate = null, int limit = 100, CancellationToken cancellationToken = default);

    // Reports
    Task<ExpenseSummaryReportDto> GetExpenseSummaryReportAsync(Guid companyId, Guid? branchId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
    Task<CashDiscrepancyReportDto> GetCashDiscrepancyReportAsync(Guid companyId, Guid? branchId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default);
}
