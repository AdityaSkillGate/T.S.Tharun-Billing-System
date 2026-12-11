using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

// ==========================================
// CASH & BANK ACCOUNT DTOs
// ==========================================

public class CashBankAccountDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public CashBankAccountType AccountType { get; set; }
    public string AccountTypeName => AccountType.ToString();
    public string? BankName { get; set; }
    public string? AccountNumberMasked { get; set; }
    public string? IFSC { get; set; }
    public string? BankBranchName { get; set; }
    public Guid LinkedGeneralLedgerAccountId { get; set; }
    public string LinkedGeneralLedgerAccountCode { get; set; } = string.Empty;
    public string LinkedGeneralLedgerAccountName { get; set; } = string.Empty;
    public decimal OpeningBalance { get; set; }
    public DateTime OpeningBalanceDate { get; set; }
    public decimal CurrentBalance { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCashBankAccountRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    public Guid? BranchId { get; set; }

    [Required]
    [MaxLength(32)]
    public string AccountCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string AccountName { get; set; } = string.Empty;

    public CashBankAccountType AccountType { get; set; }

    [MaxLength(128)]
    public string? BankName { get; set; }

    [MaxLength(64)]
    public string? AccountNumber { get; set; }

    [MaxLength(16)]
    public string? IFSC { get; set; }

    [MaxLength(128)]
    public string? BankBranchName { get; set; }

    public Guid? LinkedGeneralLedgerAccountId { get; set; }

    public decimal OpeningBalance { get; set; } = 0.00m;

    public DateTime OpeningBalanceDate { get; set; } = DateTime.UtcNow;

    public bool IsDefault { get; set; } = false;
}

public class UpdateCashBankAccountRequest
{
    [Required]
    [MaxLength(128)]
    public string AccountName { get; set; } = string.Empty;

    [MaxLength(128)]
    public string? BankName { get; set; }

    [MaxLength(16)]
    public string? IFSC { get; set; }

    [MaxLength(128)]
    public string? BankBranchName { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDefault { get; set; } = false;
}

// ==========================================
// CASH & BANK TRANSACTION DTOs
// ==========================================

public class CashBankTransactionDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid CashBankAccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public CashBankTransactionType TransactionType { get; set; }
    public string TransactionTypeName => TransactionType.ToString();
    public DateTime TransactionDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? SourceDocumentType { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string? JournalNumber { get; set; }
    public bool IsReconciled { get; set; }
    public DateTime? ReconciledAt { get; set; }
    public Guid? BankReconciliationId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateBankAdjustmentRequest
{
    [Required]
    public Guid CashBankAccountId { get; set; }

    [Required]
    public CashBankTransactionType TransactionType { get; set; } // BankCharge, Interest, Adjustment

    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    [MaxLength(64)]
    public string? ReferenceNumber { get; set; }

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;
}

// ==========================================
// INTERNAL TRANSFER DTOs
// ==========================================

public class InternalTransferDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string TransferNumber { get; set; } = string.Empty;
    public Guid SourceAccountId { get; set; }
    public string SourceAccountName { get; set; } = string.Empty;
    public Guid DestinationAccountId { get; set; }
    public string DestinationAccountName { get; set; } = string.Empty;
    public DateTime TransferDate { get; set; }
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public InternalTransferStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public Guid? JournalEntryId { get; set; }
    public string? JournalNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateInternalTransferRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    [Required]
    public Guid SourceAccountId { get; set; }

    [Required]
    public Guid DestinationAccountId { get; set; }

    public DateTime TransferDate { get; set; } = DateTime.UtcNow;

    [Range(0.01, 999999999.99, ErrorMessage = "Transfer amount must be greater than zero.")]
    public decimal Amount { get; set; }

    [MaxLength(64)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }
}

// ==========================================
// BANK STATEMENT IMPORT & RECONCILIATION DTOs
// ==========================================

public class BankStatementLineDto
{
    public Guid Id { get; set; }
    public Guid BankReconciliationId { get; set; }
    public Guid CashBankAccountId { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime? ValueDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public decimal DebitAmount { get; set; }  // Withdrawal
    public decimal CreditAmount { get; set; } // Deposit
    public decimal BalanceAfter { get; set; }
    public bool IsMatched { get; set; }
    public Guid? MatchedCashBankTransactionId { get; set; }
    public DateTime? MatchedAt { get; set; }
}

public class BankStatementImportRequest
{
    [Required]
    public Guid CashBankAccountId { get; set; }

    public Guid? BankReconciliationId { get; set; }

    [Required]
    public string CsvContent { get; set; } = string.Empty;

    public string DateFormat { get; set; } = "dd/MM/yyyy";
    public int DateColumnIndex { get; set; } = 0;
    public int DescriptionColumnIndex { get; set; } = 1;
    public int ReferenceColumnIndex { get; set; } = 2;
    public int DebitColumnIndex { get; set; } = 3;
    public int CreditColumnIndex { get; set; } = 4;
    public int BalanceColumnIndex { get; set; } = 5;
    public bool HasHeader { get; set; } = true;
}

public class BankStatementImportResultDto
{
    public Guid CashBankAccountId { get; set; }
    public int TotalLinesRead { get; set; }
    public int SuccessfullyImported { get; set; }
    public int DuplicatesSkipped { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public List<BankStatementLineDto> ImportedLines { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public class BankReconciliationDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid CashBankAccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public string AccountNumberMasked { get; set; } = string.Empty;
    public string ReconciliationNumber { get; set; } = string.Empty;
    public DateTime StatementStartDate { get; set; }
    public DateTime StatementEndDate { get; set; }
    public decimal StatementOpeningBalance { get; set; }
    public decimal StatementClosingBalance { get; set; }
    public decimal BookBalance { get; set; }
    public decimal MatchedAmount { get; set; }
    public decimal UnmatchedStatementAmount { get; set; }
    public decimal UnmatchedBookAmount { get; set; }
    public decimal ReconciliationDifference { get; set; }
    public BankReconciliationStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public string? Notes { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CompletedByUserName { get; set; }
    public int TotalStatementLines { get; set; }
    public int MatchedStatementLines { get; set; }
    public List<BankStatementLineDto> StatementLines { get; set; } = new();
    public List<CashBankTransactionDto> UnmatchedBookTransactions { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class StartBankReconciliationRequest
{
    [Required]
    public Guid CashBankAccountId { get; set; }

    [Required]
    public DateTime StatementStartDate { get; set; }

    [Required]
    public DateTime StatementEndDate { get; set; }

    public decimal StatementOpeningBalance { get; set; } = 0.00m;

    [Required]
    public decimal StatementClosingBalance { get; set; }

    public string? Notes { get; set; }
}

public class MatchTransactionRequest
{
    [Required]
    public Guid BankReconciliationId { get; set; }

    [Required]
    public Guid StatementLineId { get; set; }

    [Required]
    public Guid CashBankTransactionId { get; set; }

    public string? Notes { get; set; }
}

public class CompleteBankReconciliationRequest
{
    [MaxLength(512)]
    public string? OutstandingExplanationNotes { get; set; }
}
