using System;
using System.Collections.Generic;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Expenses;

public class ExpenseCategory : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid? LinkedGeneralLedgerAccountId { get; set; }
    public Account? LinkedGeneralLedgerAccount { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ExpenseVoucher> Vouchers { get; set; } = new List<ExpenseVoucher>();
}

public class ExpenseVoucher : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string VoucherNumber { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; }

    public Guid ExpenseCategoryId { get; set; }
    public ExpenseCategory? ExpenseCategory { get; set; }

    public string Payee { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public bool IsGstClaimable { get; set; } = false;

    public ExpensePaymentMethod PaymentMethod { get; set; } = ExpensePaymentMethod.Cash;
    public Guid? CashBankAccountId { get; set; }
    public CashBankAccount? CashBankAccount { get; set; }

    public string? ReferenceNumber { get; set; }
    public string? AttachmentReference { get; set; }

    public Guid CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public Guid? ApprovedByUserId { get; set; }
    public User? ApprovedByUser { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public string? RejectionReason { get; set; }

    public string? ReversalReason { get; set; }
    public DateTime? ReversedAt { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public User? ReversedByUser { get; set; }

    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;

    public Guid? JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }

    public Guid? CashBankTransactionId { get; set; }
    public CashBankTransaction? CashBankTransaction { get; set; }
}

public class PettyCashFund : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string FundName { get; set; } = string.Empty;
    public decimal OpeningFloat { get; set; }
    public decimal CurrentBalance { get; set; }
    public DateTime? LastReconciliationDate { get; set; }

    public Guid? LinkedCashBankAccountId { get; set; }
    public CashBankAccount? LinkedCashBankAccount { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<PettyCashTransaction> Transactions { get; set; } = new List<PettyCashTransaction>();
    public ICollection<PettyCashCount> Counts { get; set; } = new List<PettyCashCount>();
}

public class PettyCashTransaction : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid PettyCashFundId { get; set; }
    public PettyCashFund? PettyCashFund { get; set; }

    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public PettyCashTransactionType TransactionType { get; set; }
    public DateTime TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid? ExpenseVoucherId { get; set; }
    public ExpenseVoucher? ExpenseVoucher { get; set; }

    public Guid CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
}

public class PettyCashCount : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid PettyCashFundId { get; set; }
    public PettyCashFund? PettyCashFund { get; set; }

    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public DateTime CountDate { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal TotalReplenishments { get; set; }
    public decimal TotalDisbursements { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal PhysicalCashCount { get; set; }
    public decimal Discrepancy { get; set; } // Physical - Expected

    public Guid CountedByUserId { get; set; }
    public User? CountedByUser { get; set; }

    public Guid? ApprovedByUserId { get; set; }
    public User? ApprovedByUser { get; set; }

    public string Status { get; set; } = "Reconciled";
    public string? Notes { get; set; }
}

public class DailyBranchClosing : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public string ClosingNumber { get; set; } = string.Empty;
    public DateTime ClosingDate { get; set; } // Date represented in UTC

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
    public decimal Discrepancy { get; set; } // Physical - Expected

    public DailyClosingStatus Status { get; set; } = DailyClosingStatus.Open;

    public Guid ClosingUserId { get; set; }
    public User? ClosingByUser { get; set; }
    public DateTime? ClosedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }
    public User? ApprovedByUser { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public Guid? ReopenedByUserId { get; set; }
    public User? ReopenedByUser { get; set; }
    public DateTime? ReopenedAt { get; set; }
    public string? ReopenReason { get; set; }

    public string? Notes { get; set; }
    public string? DenominationDetailsJson { get; set; }

    public ICollection<CashDrawerAuditLog> DrawerAuditLogs { get; set; } = new List<CashDrawerAuditLog>();
}

public class CashDrawerAuditLog : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public Guid? DailyBranchClosingId { get; set; }
    public DailyBranchClosing? DailyBranchClosing { get; set; }

    public CashDrawerActionType ActionType { get; set; }
    public DateTime ActionDate { get; set; }
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public string? Notes { get; set; }
}
