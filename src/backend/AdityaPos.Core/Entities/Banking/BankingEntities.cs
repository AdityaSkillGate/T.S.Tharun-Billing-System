using System;
using System.Collections.Generic;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Banking;

public class CashBankAccount : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; } // Null for company-wide bank accounts
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public CashBankAccountType AccountType { get; set; }
    public string? BankName { get; set; }
    public string? AccountNumberMasked { get; set; }
    public string? IFSC { get; set; }
    public string? BranchName { get; set; }
    public Guid LinkedGeneralLedgerAccountId { get; set; }
    public decimal OpeningBalance { get; set; } = 0.00m;
    public DateTime OpeningBalanceDate { get; set; } = DateTime.UtcNow;
    public decimal CurrentBalance { get; set; } = 0.00m;
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = false;

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Account? LinkedGeneralLedgerAccount { get; set; }
    public ICollection<CashBankTransaction> Transactions { get; set; } = new List<CashBankTransaction>();
    public ICollection<BankReconciliation> Reconciliations { get; set; } = new List<BankReconciliation>();
}

public class CashBankTransaction : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid CashBankAccountId { get; set; }
    public CashBankTransactionType TransactionType { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string? ReferenceNumber { get; set; }
    public decimal DebitAmount { get; set; } = 0.00m;  // Funds IN (Receipt, Deposit)
    public decimal CreditAmount { get; set; } = 0.00m; // Funds OUT (Payment, Withdrawal, Charges)
    public decimal RunningBalance { get; set; } = 0.00m;
    public string Description { get; set; } = string.Empty;
    public string? SourceDocumentType { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public Guid? JournalEntryId { get; set; }
    public bool IsReconciled { get; set; } = false;
    public DateTime? ReconciledAt { get; set; }
    public Guid? BankReconciliationId { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public CashBankAccount? CashBankAccount { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public BankReconciliation? BankReconciliation { get; set; }
    public User? CreatedByUser { get; set; }
}

public class InternalTransfer : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public Guid SourceAccountId { get; set; }
    public Guid DestinationAccountId { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; } = 0.00m;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public InternalTransferStatus Status { get; set; } = InternalTransferStatus.Completed;
    public Guid? SourceTransactionId { get; set; }
    public Guid? DestinationTransactionId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public CashBankAccount? SourceAccount { get; set; }
    public CashBankAccount? DestinationAccount { get; set; }
    public CashBankTransaction? SourceTransaction { get; set; }
    public CashBankTransaction? DestinationTransaction { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public User? CreatedByUser { get; set; }
}

public class BankReconciliation : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CashBankAccountId { get; set; }
    public string ReconciliationNumber { get; set; } = string.Empty;
    public DateTime StatementStartDate { get; set; }
    public DateTime StatementEndDate { get; set; }
    public decimal StatementOpeningBalance { get; set; } = 0.00m;
    public decimal StatementClosingBalance { get; set; } = 0.00m;
    public decimal BookBalance { get; set; } = 0.00m;
    public decimal MatchedAmount { get; set; } = 0.00m;
    public decimal UnmatchedStatementAmount { get; set; } = 0.00m;
    public decimal UnmatchedBookAmount { get; set; } = 0.00m;
    public decimal ReconciliationDifference { get; set; } = 0.00m;
    public BankReconciliationStatus Status { get; set; } = BankReconciliationStatus.Draft;
    public string? Notes { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Guid? CompletedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public CashBankAccount? CashBankAccount { get; set; }
    public User? CompletedByUser { get; set; }
    public ICollection<BankStatementLine> StatementLines { get; set; } = new List<BankStatementLine>();
    public ICollection<BankTransactionMatch> Matches { get; set; } = new List<BankTransactionMatch>();
}

public class BankStatementLine : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BankReconciliationId { get; set; }
    public Guid CashBankAccountId { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime? ValueDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public decimal DebitAmount { get; set; } = 0.00m;  // Withdrawal from bank
    public decimal CreditAmount { get; set; } = 0.00m; // Deposit into bank
    public decimal BalanceAfter { get; set; } = 0.00m;
    public bool IsMatched { get; set; } = false;
    public Guid? MatchedCashBankTransactionId { get; set; }
    public DateTime? MatchedAt { get; set; }
    public string ImportHash { get; set; } = string.Empty;

    public Tenant? Tenant { get; set; }
    public BankReconciliation? BankReconciliation { get; set; }
    public CashBankAccount? CashBankAccount { get; set; }
    public CashBankTransaction? MatchedCashBankTransaction { get; set; }
}

public class BankTransactionMatch : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BankReconciliationId { get; set; }
    public Guid BankStatementLineId { get; set; }
    public Guid CashBankTransactionId { get; set; }
    public decimal MatchedAmount { get; set; } = 0.00m;
    public decimal Difference { get; set; } = 0.00m;
    public string? Notes { get; set; }
    public Guid? MatchedByUserId { get; set; }
    public DateTime MatchedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public BankReconciliation? BankReconciliation { get; set; }
    public BankStatementLine? BankStatementLine { get; set; }
    public CashBankTransaction? CashBankTransaction { get; set; }
    public User? MatchedByUser { get; set; }
}
