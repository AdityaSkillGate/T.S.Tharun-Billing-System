using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IEstimateService
{
    Task<EstimatePagedResponseDto> GetEstimatesAsync(
        Guid? companyId,
        Guid? branchId,
        Guid? customerId,
        EstimateStatus? status,
        string? search,
        string? financialYear,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        string? sortBy,
        string? sortDir,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<EstimateDto> GetEstimateByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> CreateEstimateAsync(CreateOrUpdateEstimateRequest request, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> UpdateDraftEstimateAsync(Guid id, CreateOrUpdateEstimateRequest request, Guid userId, CancellationToken cancellationToken = default);

    Task DeleteEstimateAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> MarkSentAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> AcceptEstimateAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> RejectEstimateAsync(Guid id, string? reason, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> ExpireEstimateAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateConversionPreviewDto> GetConversionPreviewAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateDto> ConvertToInvoiceAsync(Guid id, ConvertEstimateToInvoiceRequest request, Guid userId, CancellationToken cancellationToken = default);

    Task<EstimateReportsDto> GetEstimateReportsAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        int expiringWithinDays,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportEstimatesReportAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        string format,
        Guid userId,
        CancellationToken cancellationToken = default);
}
