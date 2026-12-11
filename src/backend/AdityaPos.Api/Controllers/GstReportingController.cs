using System;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/gst-reporting")]
[Route("api/v1/gst-reporting")]
public class GstReportingController : ControllerBase
{
    private readonly IGstReportingService _gstService;

    public GstReportingController(IGstReportingService gstService)
    {
        _gstService = gstService;
    }

    /// <summary>
    /// Gets detailed Outward Sales GST Register (GSTR-1 Preparation)
    /// </summary>
    [HttpGet("sales-register")]
    public async Task<ActionResult<GstSalesRegisterResponseDto>> GetSalesRegister(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] GstSupplyType? supplyType,
        [FromQuery] string? hsnCode,
        CancellationToken cancellationToken)
    {
        var request = new GstSalesRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate,
            SupplyType = supplyType,
            HsnCode = hsnCode
        };

        var result = await _gstService.GetSalesGstRegisterAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Gets detailed Inward Purchase GST Register (GSTR-2B Workup)
    /// </summary>
    [HttpGet("purchase-register")]
    public async Task<ActionResult<GstPurchaseRegisterResponseDto>> GetPurchaseRegister(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? supplierId,
        [FromQuery] ItcEligibility? itcEligibility,
        CancellationToken cancellationToken)
    {
        var request = new GstPurchaseRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate,
            SupplierId = supplierId,
            ItcEligibility = itcEligibility
        };

        var result = await _gstService.GetPurchaseGstRegisterAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Gets Comprehensive GST Summary (GSTR-3B Preparation Format)
    /// </summary>
    [HttpGet("summary")]
    public async Task<ActionResult<GstComprehensiveSummaryDto>> GetComprehensiveSummary(
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var result = await _gstService.GetComprehensiveGstSummaryAsync(
            companyId, fromDate, toDate, branchId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Runs GST Data Validation & Exception Audit
    /// </summary>
    [HttpGet("validation-report")]
    public async Task<ActionResult<GstValidationExceptionReportDto>> GetValidationReport(
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var result = await _gstService.ValidateGstComplianceAsync(
            companyId, fromDate, toDate, branchId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Exports Sales GST Register as CSV
    /// </summary>
    [HttpGet("export/sales-csv")]
    public async Task<IActionResult> ExportSalesCsv(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] GstSupplyType? supplyType,
        [FromQuery] string? hsnCode,
        CancellationToken cancellationToken)
    {
        var request = new GstSalesRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate,
            SupplyType = supplyType,
            HsnCode = hsnCode
        };

        var bytes = await _gstService.ExportSalesGstRegisterCsvAsync(request, cancellationToken);
        var filename = $"GST_Sales_Register_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }

    /// <summary>
    /// Exports Purchase GST Register as CSV
    /// </summary>
    [HttpGet("export/purchase-csv")]
    public async Task<IActionResult> ExportPurchaseCsv(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? supplierId,
        [FromQuery] ItcEligibility? itcEligibility,
        CancellationToken cancellationToken)
    {
        var request = new GstPurchaseRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate,
            SupplierId = supplierId,
            ItcEligibility = itcEligibility
        };

        var bytes = await _gstService.ExportPurchaseGstRegisterCsvAsync(request, cancellationToken);
        var filename = $"GST_Purchase_Register_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }

    /// <summary>
    /// Exports Comprehensive GST Summary as CSV
    /// </summary>
    [HttpGet("export/summary-csv")]
    public async Task<IActionResult> ExportSummaryCsv(
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var bytes = await _gstService.ExportGstSummaryCsvAsync(
            companyId, fromDate, toDate, branchId, cancellationToken);
        var filename = $"GST_Comprehensive_Summary_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }

    /// <summary>
    /// Exports GST Validation & Exception Report as CSV
    /// </summary>
    [HttpGet("export/validation-csv")]
    public async Task<IActionResult> ExportValidationCsv(
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var bytes = await _gstService.ExportValidationExceptionsCsvAsync(
            companyId, fromDate, toDate, branchId, cancellationToken);
        var filename = $"GST_Validation_Exceptions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }
}
