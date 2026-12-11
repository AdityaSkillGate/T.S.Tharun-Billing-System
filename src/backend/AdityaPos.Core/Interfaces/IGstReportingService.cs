using System;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

public interface IGstReportingService
{
    // Sales Register (GSTR-1)
    Task<GstSalesRegisterResponseDto> GetSalesGstRegisterAsync(
        GstSalesRegisterFilterRequest request,
        CancellationToken cancellationToken = default);

    // Purchase Register (GSTR-2B)
    Task<GstPurchaseRegisterResponseDto> GetPurchaseGstRegisterAsync(
        GstPurchaseRegisterFilterRequest request,
        CancellationToken cancellationToken = default);

    // Comprehensive GST Summary (GSTR-3B preparation)
    Task<GstComprehensiveSummaryDto> GetComprehensiveGstSummaryAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    // GST Validation & Exception Report
    Task<GstValidationExceptionReportDto> ValidateGstComplianceAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    // Export CSVs
    Task<byte[]> ExportSalesGstRegisterCsvAsync(
        GstSalesRegisterFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportPurchaseGstRegisterCsvAsync(
        GstPurchaseRegisterFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportGstSummaryCsvAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportValidationExceptionsCsvAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);
}
