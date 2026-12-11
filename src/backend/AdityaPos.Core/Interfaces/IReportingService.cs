using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

public interface IReportingService
{
    Task<OwnerDashboardMetricsDto> GetOwnerDashboardMetricsAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);

    Task<List<SalesReportRowDto>> GetSalesReportAsync(
        SalesReportFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<List<InventoryValuationReportRowDto>> GetInventoryValuationReportAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);

    Task<GstSummaryReportDto> GetGstSummaryReportAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);

    Task<OutstandingReportDto> GetOutstandingReportAsync(
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportSalesReportCsvAsync(
        SalesReportFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportInventoryValuationCsvAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);
}
