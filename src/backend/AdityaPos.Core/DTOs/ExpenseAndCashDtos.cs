using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

// ==========================================
// EXPENSE CATEGORY DTOs
// ==========================================

public class ExpenseCategoryDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? LinkedGeneralLedgerAccountId { get; set; }
    public string? LinkedGeneralLedgerAccountCode { get; set; }
    public string? LinkedGeneralLedgerAccountName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateExpenseCategoryRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }

    [Required]
    [MaxLength(32)]
    public string CategoryCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string CategoryName { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? Description { get; set; }

    public Guid? LinkedGeneralLedgerAccountId { get; set; }
}

public class UpdateExpenseCategoryRequest
{
    [Required]
    [MaxLength(128)]
    public string CategoryName { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? Description { get; set; }

    public Guid? LinkedGeneralLedgerAccountId { get; set; }
    public bool IsActive { get; set; } = true;
}

// ==========================================
// EXPENSE VOUCHER DTOs
// ==========================================

public class ExpenseVoucherDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string VoucherNumber { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; }

    public Guid ExpenseCategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;

    public string Payee { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public bool IsGstClaimable { get; set; }

    public ExpensePaymentMethod PaymentMethod { get; set; }
    public string PaymentMethodName => PaymentMethod.ToString();

    public Guid? CashBankAccountId { get; set; }
    public string? CashBankAccountName { get; set; }

    public string? ReferenceNumber { get; set; }
    public string? AttachmentReference { get; set; }

    public Guid CreatedByUserId { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;

    public Guid? ApprovedByUserId { get; set; }
    public string? ApprovedByUserName { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public string? RejectionReason { get; set; }
    public string? ReversalReason { get; set; }
    public DateTime? ReversedAt { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public string? ReversedByUserName { get; set; }

    public ExpenseStatus Status { get; set; }
    public string StatusName => Status.ToString();

    public Guid? JournalEntryId { get; set; }
    public string? JournalNumber { get; set; }

    public Guid? CashBankTransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateExpenseVoucherRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    [Required]
    public Guid BranchId { get; set; }

    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;

    [Required]
    public Guid ExpenseCategoryId { get; set; }

    [Required]
    [MaxLength(256)]
    public string Payee { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 999999999.99, ErrorMessage = "Amount must be strictly greater than zero.")]
    public decimal Amount { get; set; }

    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public bool IsGstClaimable { get; set; } = false;

    public ExpensePaymentMethod PaymentMethod { get; set; } = ExpensePaymentMethod.Cash;
    public Guid? CashBankAccountId { get; set; }

    [MaxLength(128)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(512)]
    public string? AttachmentReference { get; set; }

    public bool SubmitImmediately { get; set; } = false;
    public bool PostImmediatelyIfAuthorized { get; set; } = false;
}

public class UpdateExpenseVoucherRequest
{
    public DateTime ExpenseDate { get; set; }
    public Guid ExpenseCategoryId { get; set; }

    [Required]
    [MaxLength(256)]
    public string Payee { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public bool IsGstClaimable { get; set; }

    public ExpensePaymentMethod PaymentMethod { get; set; }
    public Guid? CashBankAccountId { get; set; }

    [MaxLength(128)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(512)]
    public string? AttachmentReference { get; set; }
}

public class RejectExpenseRequest
{
    [Required]
    [MaxLength(512)]
    public string Reason { get; set; } = string.Empty;
}

public class ReverseExpenseRequest
{
    [Required]
    [MaxLength(512)]
    public string Reason { get; set; } = string.Empty;
}

// ==========================================
// PETTY CASH DTOs
// ==========================================

public class PettyCashFundDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string FundName { get; set; } = string.Empty;
    public decimal OpeningFloat { get; set; }
    public decimal CurrentBalance { get; set; }
    public DateTime? LastReconciliationDate { get; set; }
    public Guid? LinkedCashBankAccountId { get; set; }
    public string? LinkedCashBankAccountName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePettyCashFundRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    [Required]
    public Guid BranchId { get; set; }

    [Required]
    [MaxLength(128)]
    public string FundName { get; set; } = string.Empty;

    public decimal OpeningFloat { get; set; } = 5000m;
    public Guid? LinkedCashBankAccountId { get; set; }
}

public class PettyCashTransactionDto
{
    public Guid Id { get; set; }
    public Guid PettyCashFundId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public PettyCashTransactionType TransactionType { get; set; }
    public string TransactionTypeName => TransactionType.ToString();
    public DateTime TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? ExpenseVoucherId { get; set; }
    public string? VoucherNumber { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ReplenishPettyCashRequest
{
    [Required]
    public Guid PettyCashFundId { get; set; }

    [Range(0.01, 999999999.99, ErrorMessage = "Replenishment amount must be greater than zero.")]
    public decimal Amount { get; set; }

    public DateTime ReplenishDate { get; set; } = DateTime.UtcNow;
    public Guid? SourceCashBankAccountId { get; set; }

    [MaxLength(128)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(512)]
    public string? Description { get; set; }
}

public class PettyCashCountDto
{
    public Guid Id { get; set; }
    public Guid PettyCashFundId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public DateTime CountDate { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal TotalReplenishments { get; set; }
    public decimal TotalDisbursements { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal PhysicalCashCount { get; set; }
    public decimal Discrepancy { get; set; }
    public string CountedByUserName { get; set; } = string.Empty;
    public string? ApprovedByUserName { get; set; }
    public string Status { get; set; } = "Reconciled";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RecordPettyCashCountRequest
{
    [Required]
    public Guid PettyCashFundId { get; set; }
    public DateTime CountDate { get; set; } = DateTime.UtcNow;

    [Range(0, 999999999.99)]
    public decimal PhysicalCashCount { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }
}

// ==========================================
// DAILY BRANCH CLOSING DTOs
// ==========================================

public class DailyBranchClosingDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string ClosingNumber { get; set; } = string.Empty;
    public DateTime ClosingDate { get; set; }

    public decimal OpeningCash { get; set; }
    public decimal CashSales { get; set; }
    public decimal CashCustomerReceipts { get; set; }
    public decimal CashSupplierPayments { get; set; }
    public decimal CashExpenses { get; set; }
    public decimal CashDeposits { get; set; }
    public decimal CashWithdrawals { get; set; }
    public decimal CashAdditions { get; set; }
    public decimal CashRemovals { get; set; }

    public decimal ExpectedClosingCash { get; set; }
    public decimal PhysicalCashCount { get; set; }
    public decimal Discrepancy { get; set; }

    public DailyClosingStatus Status { get; set; }
    public string StatusName => Status.ToString();

    public Guid ClosingUserId { get; set; }
    public string ClosingUserName { get; set; } = string.Empty;
    public DateTime? ClosedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }
    public string? ApprovedByUserName { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public Guid? ReopenedByUserId { get; set; }
    public string? ReopenedByUserName { get; set; }
    public DateTime? ReopenedAt { get; set; }
    public string? ReopenReason { get; set; }

    public string? Notes { get; set; }
    public string? DenominationDetailsJson { get; set; }

    public List<CashDrawerAuditLogDto> DrawerAuditLogs { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class PreviewDailyClosingDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public DateTime ClosingDate { get; set; }

    public decimal OpeningCash { get; set; }
    public decimal CashSales { get; set; }
    public decimal CashCustomerReceipts { get; set; }
    public decimal CashSupplierPayments { get; set; }
    public decimal CashExpenses { get; set; }
    public decimal CashDeposits { get; set; }
    public decimal CashWithdrawals { get; set; }
    public decimal CashAdditions { get; set; }
    public decimal CashRemovals { get; set; }
    public decimal ExpectedClosingCash { get; set; }

    public bool IsAlreadyClosed { get; set; }
    public Guid? ExistingClosingId { get; set; }
}

public class SubmitDailyClosingRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    [Required]
    public Guid BranchId { get; set; }
    public DateTime ClosingDate { get; set; } = DateTime.UtcNow;

    [Range(0, 999999999.99)]
    public decimal PhysicalCashCount { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }

    public string? DenominationDetailsJson { get; set; }
}

public class ReopenDailyClosingRequest
{
    [Required]
    [MaxLength(512)]
    public string Reason { get; set; } = string.Empty;
}

public class CashDrawerActionRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    [Required]
    public Guid BranchId { get; set; }

    public CashDrawerActionType ActionType { get; set; } // CashAddition or CashRemoval

    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    public DateTime ActionDate { get; set; } = DateTime.UtcNow;

    [MaxLength(128)]
    public string? ReferenceNumber { get; set; }

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? Notes { get; set; }
}

public class CashDrawerAuditLogDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DailyBranchClosingId { get; set; }
    public CashDrawerActionType ActionType { get; set; }
    public string ActionTypeName => ActionType.ToString();
    public DateTime ActionDate { get; set; }
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ==========================================
// REPORTS DTOs
// ==========================================

public class ExpenseSummaryReportDto
{
    public decimal TotalExpenses { get; set; }
    public decimal TotalTaxableAmount { get; set; }
    public decimal TotalGstAmount { get; set; }
    public int TotalVouchersCount { get; set; }
    public List<ExpenseCategorySummaryItemDto> CategoryBreakdown { get; set; } = new();
    public List<ExpenseBranchSummaryItemDto> BranchBreakdown { get; set; } = new();
    public List<ExpensePaymentMethodSummaryItemDto> PaymentMethodBreakdown { get; set; } = new();
}

public class ExpenseCategorySummaryItemDto
{
    public Guid CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int VoucherCount { get; set; }
    public decimal Percentage { get; set; }
}

public class ExpenseBranchSummaryItemDto
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int VoucherCount { get; set; }
}

public class ExpensePaymentMethodSummaryItemDto
{
    public ExpensePaymentMethod PaymentMethod { get; set; }
    public string PaymentMethodName => PaymentMethod.ToString();
    public decimal TotalAmount { get; set; }
    public int VoucherCount { get; set; }
}

public class CashDiscrepancyReportDto
{
    public decimal TotalShortage { get; set; }
    public decimal TotalExcess { get; set; }
    public decimal NetDiscrepancy { get; set; }
    public int TotalClosingsAnalyzed { get; set; }
    public int DiscrepancyClosingsCount { get; set; }
    public List<DailyBranchClosingDto> ClosingsWithDiscrepancies { get; set; } = new();
}
