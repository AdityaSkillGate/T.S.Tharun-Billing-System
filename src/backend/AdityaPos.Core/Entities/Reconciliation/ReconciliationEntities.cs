using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Reconciliation;

public class ReconciliationRun : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public string RunNumber { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public Guid? StartedByUserId { get; set; }
    public ReconciliationRunStatus Status { get; set; } = ReconciliationRunStatus.Pending;
    public ReconciliationScope Scope { get; set; } = ReconciliationScope.All;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public int TotalChecks { get; set; } = 0;
    public int PassedChecks { get; set; } = 0;
    public int WarningChecks { get; set; } = 0;
    public int FailedChecks { get; set; } = 0;
    public decimal TotalFinancialDiscrepancy { get; set; } = 0.00m;
    public decimal TotalInventoryDiscrepancy { get; set; } = 0.00m;
    public string? Notes { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public User? StartedByUser { get; set; }
    public ICollection<ReconciliationResult> Results { get; set; } = new List<ReconciliationResult>();
}

public class ReconciliationResult : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ReconciliationRunId { get; set; }
    public ReconciliationCategory Category { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; } = 0.00m;
    public decimal ActualValue { get; set; } = 0.00m;
    public decimal Discrepancy { get; set; } = 0.00m;
    public string UnitOfMeasure { get; set; } = "INR"; // "INR", "Units", etc.
    public ReconciliationSeverity Severity { get; set; } = ReconciliationSeverity.Info;
    public ReconciliationStatus Status { get; set; } = ReconciliationStatus.Passed;
    public string Explanation { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }

    public Tenant? Tenant { get; set; }
    public ReconciliationRun? ReconciliationRun { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
}
