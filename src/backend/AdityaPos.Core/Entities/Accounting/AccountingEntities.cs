using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Accounting;

/// <summary>
/// Represents an account in the Chart of Accounts, scoped by legal company.
/// </summary>
public class Account : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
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

    public bool IsSystemAccount { get; set; } = false;
    public bool IsActive { get; set; } = true;

    [MaxLength(512)]
    public string? Description { get; set; }

    // Navigation properties
    public Company? Company { get; set; }
    public Account? ParentAccount { get; set; }
    public ICollection<Account> SubAccounts { get; set; } = new List<Account>();
    public ICollection<JournalLine> JournalLines { get; set; } = new List<JournalLine>();
}

/// <summary>
/// Represents a double-entry general ledger journal entry.
/// </summary>
public class JournalEntry : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }

    [Required]
    [MaxLength(64)]
    public string JournalNumber { get; set; } = string.Empty;

    public DateTime JournalDate { get; set; } = DateTime.UtcNow;

    public JournalSourceModule SourceModule { get; set; } = JournalSourceModule.General;

    [MaxLength(64)]
    public string SourceDocumentType { get; set; } = string.Empty;

    public Guid? SourceDocumentId { get; set; }

    [MaxLength(128)]
    public string? SourceDocumentNumber { get; set; }

    [Required]
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;

    public JournalStatus Status { get; set; } = JournalStatus.Draft;

    public decimal TotalDebit { get; set; } = 0.00m;
    public decimal TotalCredit { get; set; } = 0.00m;

    public Guid? CreatedByUserId { get; set; }
    public Guid? PostedByUserId { get; set; }
    public DateTime? PostedAt { get; set; }

    public Guid? ReversalOfJournalEntryId { get; set; }
    public Guid? ReversedByJournalEntryId { get; set; }

    [MaxLength(512)]
    public string? Notes { get; set; }

    // Navigation properties
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public User? CreatedByUser { get; set; }
    public User? PostedByUser { get; set; }
    public JournalEntry? ReversalOf { get; set; }
    public ICollection<JournalLine> Lines { get; set; } = new List<JournalLine>();
}

/// <summary>
/// Represents an individual debit or credit line within a journal entry.
/// </summary>
public class JournalLine : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }

    public int LineNumber { get; set; } = 1;

    public decimal DebitAmount { get; set; } = 0.00m;
    public decimal CreditAmount { get; set; } = 0.00m;

    [MaxLength(512)]
    public string? Description { get; set; }

    // Subledger cross-references
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? BranchId { get; set; }

    // Navigation properties
    public JournalEntry? JournalEntry { get; set; }
    public Account? Account { get; set; }
    public Customer? Customer { get; set; }
    public Supplier? Supplier { get; set; }
    public Branch? Branch { get; set; }
}

/// <summary>
/// Sequence table for gapless journal numbers per company and year.
/// </summary>
public class JournalSequence : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public int Year { get; set; }
    public int LastSequenceNumber { get; set; } = 0;

    public Company? Company { get; set; }
}
