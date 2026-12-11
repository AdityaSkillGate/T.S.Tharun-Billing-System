using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IReconciliationService
{
    Task<ReconciliationRunDto> ExecuteReconciliationRunAsync(StartReconciliationRequest request, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<List<ReconciliationRunDto>> GetReconciliationRunsAsync(Guid? companyId = null, Guid? branchId = null, int limit = 20, CancellationToken cancellationToken = default);
    Task<ReconciliationRunDto> GetReconciliationRunByIdAsync(Guid runId, CancellationToken cancellationToken = default);
    Task<List<ReconciliationResultDto>> GetReconciliationResultsAsync(Guid runId, ReconciliationCategory? category = null, ReconciliationSeverity? severity = null, CancellationToken cancellationToken = default);
    Task<ReconciliationSummaryDto> GetReconciliationSummaryAsync(Guid? companyId = null, CancellationToken cancellationToken = default);
    Task<ReconciliationComparisonDto> CompareReconciliationRunsAsync(Guid baseRunId, Guid compareRunId, CancellationToken cancellationToken = default);
    Task<byte[]> ExportReconciliationCsvAsync(Guid runId, CancellationToken cancellationToken = default);
}
