using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class StartReconciliationRequest
{
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public ReconciliationScope Scope { get; set; } = ReconciliationScope.All;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Notes { get; set; }
}

public class ReconciliationRunDto
{
    public Guid Id { get; set; }
    public string RunNumber { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Guid? StartedByUserId { get; set; }
    public string? StartedByUserName { get; set; }
    public ReconciliationRunStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public ReconciliationScope Scope { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int TotalChecks { get; set; }
    public int PassedChecks { get; set; }
    public int WarningChecks { get; set; }
    public int FailedChecks { get; set; }
    public decimal TotalFinancialDiscrepancy { get; set; }
    public decimal TotalInventoryDiscrepancy { get; set; }
    public string? Notes { get; set; }
    public List<ReconciliationResultDto> Results { get; set; } = new();
}

public class ReconciliationResultDto
{
    public Guid Id { get; set; }
    public Guid ReconciliationRunId { get; set; }
    public ReconciliationCategory Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public decimal ActualValue { get; set; }
    public decimal Discrepancy { get; set; }
    public string UnitOfMeasure { get; set; } = "INR";
    public ReconciliationSeverity Severity { get; set; }
    public string SeverityName { get; set; } = string.Empty;
    public ReconciliationStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ReconciliationSummaryDto
{
    public int TotalChecks { get; set; }
    public int PassedChecks { get; set; }
    public int WarningChecks { get; set; }
    public int FailedChecks { get; set; }
    public decimal TotalFinancialDiscrepancy { get; set; }
    public decimal TotalInventoryDiscrepancy { get; set; }
    public ReconciliationRunDto? LatestRun { get; set; }
    public List<CompanyReconciliationSummaryDto> CompanySummaries { get; set; } = new();
    public List<CategoryReconciliationSummaryDto> CategoryBreakdowns { get; set; } = new();
}

public class CompanyReconciliationSummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public int TotalChecks { get; set; }
    public int PassedChecks { get; set; }
    public int DiscrepancyCount { get; set; }
    public decimal FinancialDiscrepancy { get; set; }
    public decimal InventoryDiscrepancy { get; set; }
}

public class CategoryReconciliationSummaryDto
{
    public ReconciliationCategory Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalChecks { get; set; }
    public int PassedChecks { get; set; }
    public int DiscrepancyCount { get; set; }
    public decimal DiscrepancyAmount { get; set; }
    public string UnitOfMeasure { get; set; } = "INR";
}

public class ReconciliationComparisonDto
{
    public ReconciliationRunDto BaseRun { get; set; } = new();
    public ReconciliationRunDto CompareRun { get; set; } = new();
    public List<ReconciliationResultDto> NewDiscrepancies { get; set; } = new();
    public List<ReconciliationResultDto> ResolvedDiscrepancies { get; set; } = new();
    public List<ReconciliationResultDto> UnchangedDiscrepancies { get; set; } = new();
    public List<ReconciliationComparisonItemDto> ChangedDiscrepancies { get; set; } = new();
}

public class ReconciliationComparisonItemDto
{
    public ReconciliationCategory Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public decimal BaseDiscrepancy { get; set; }
    public decimal CompareDiscrepancy { get; set; }
    public decimal Difference { get; set; }
    public ReconciliationSeverity Severity { get; set; }
    public string UnitOfMeasure { get; set; } = "INR";
}
