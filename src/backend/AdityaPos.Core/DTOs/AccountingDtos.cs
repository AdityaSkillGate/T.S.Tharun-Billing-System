using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

// ==========================================
// CHART OF ACCOUNTS DTOs
// ==========================================

public class AccountDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public string AccountTypeName => AccountType.ToString();
    public AccountNature AccountNature { get; set; }
    public string AccountNatureName => AccountNature.ToString();
    public Guid? ParentAccountId { get; set; }
    public string? ParentAccountName { get; set; }
    public SystemAccountRole SystemRole { get; set; }
    public string SystemRoleName => SystemRole.ToString();
    public bool IsSystemAccount { get; set; }
    public bool IsActive { get; set; }
    public string? Description { get; set; }
    public decimal DebitTotal { get; set; }
    public decimal CreditTotal { get; set; }
    public decimal CurrentBalance { get; set; }
    public int SubAccountsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateAccountRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    [Required]
    [MaxLength(32)]
    public string AccountCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string AccountName { get; set; } = string.Empty;

    public AccountType AccountType { get; set; }
    public AccountNature AccountNature { get; set; }
    public Guid? ParentAccountId { get; set; }
    public SystemAccountRole SystemRole { get; set; } = SystemAccountRole.None;

    [MaxLength(512)]
    public string? Description { get; set; }
}

public class UpdateAccountRequest
{
    [Required]
    [MaxLength(128)]
    public string AccountName { get; set; } = string.Empty;

    public Guid? ParentAccountId { get; set; }

    [MaxLength(512)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ChartOfAccountsSummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int TotalAccounts { get; set; }
    public int AssetCount { get; set; }
    public int LiabilityCount { get; set; }
    public int EquityCount { get; set; }
    public int IncomeCount { get; set; }
    public int ExpenseCount { get; set; }
    public List<AccountDto> Accounts { get; set; } = new();
}

// ==========================================
// JOURNAL ENTRY DTOs
// ==========================================

public class JournalLineDto
{
    public Guid Id { get; set; }
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public int LineNumber { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
}

public class JournalLineRequest
{
    [Required]
    public Guid AccountId { get; set; }

    [Range(0, 999999999999.99)]
    public decimal DebitAmount { get; set; } = 0.00m;

    [Range(0, 999999999999.99)]
    public decimal CreditAmount { get; set; } = 0.00m;

    [MaxLength(512)]
    public string? Description { get; set; }

    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? BranchId { get; set; }
}

public class JournalEntryDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public DateTime JournalDate { get; set; }
    public JournalSourceModule SourceModule { get; set; }
    public string SourceModuleName => SourceModule.ToString();
    public string SourceDocumentType { get; set; } = string.Empty;
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public JournalStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByUserName { get; set; }
    public Guid? PostedByUserId { get; set; }
    public string? PostedByUserName { get; set; }
    public DateTime? PostedAt { get; set; }
    public Guid? ReversalOfJournalEntryId { get; set; }
    public string? ReversalOfJournalNumber { get; set; }
    public Guid? ReversedByJournalEntryId { get; set; }
    public string? Notes { get; set; }
    public int LinesCount { get; set; }
    public List<JournalLineDto> Lines { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class CreateJournalEntryRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    public Guid? BranchId { get; set; }

    public DateTime JournalDate { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? Notes { get; set; }

    public bool PostImmediately { get; set; } = false;

    [Required]
    [MinLength(2, ErrorMessage = "A journal entry must contain at least 2 lines.")]
    public List<JournalLineRequest> Lines { get; set; } = new();
}

public class ReverseJournalEntryRequest
{
    [Required]
    [MaxLength(512)]
    public string Reason { get; set; } = string.Empty;
}

public class PostOpeningBalancesRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    public DateTime AsOfDate { get; set; } = DateTime.UtcNow;

    [MaxLength(64)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(2, ErrorMessage = "Opening balance entry requires at least 2 balanced lines.")]
    public List<JournalLineRequest> Lines { get; set; } = new();
}

// ==========================================
// GENERAL LEDGER REPORT DTOs
// ==========================================

public class GeneralLedgerFilterDto
{
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? AccountId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public JournalSourceModule? SourceModule { get; set; }
    public string? JournalNumber { get; set; }
}

public class GeneralLedgerReportDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid? AccountId { get; set; }
    public string? AccountCode { get; set; }
    public string? AccountName { get; set; }
    public AccountType? AccountType { get; set; }
    public AccountNature? AccountNature { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public decimal NetMovement { get; set; }
    public decimal ClosingBalance { get; set; }
    public List<GeneralLedgerEntryDto> Entries { get; set; } = new();
}

public class GeneralLedgerEntryDto
{
    public Guid JournalEntryId { get; set; }
    public Guid JournalLineId { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public DateTime JournalDate { get; set; }
    public JournalSourceModule SourceModule { get; set; }
    public string SourceModuleName => SourceModule.ToString();
    public string SourceDocumentType { get; set; } = string.Empty;
    public string? SourceDocumentNumber { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
    public string? BranchName { get; set; }
    public string? CustomerOrSupplierName { get; set; }
}
