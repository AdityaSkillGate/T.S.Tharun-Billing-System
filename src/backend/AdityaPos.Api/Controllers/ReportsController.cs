using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportsController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet("sales")]
    public async Task<ActionResult<List<SalesReportRowDto>>> GetSalesReport([FromQuery] SalesReportFilterRequest request)
    {
        var result = await _reportingService.GetSalesReportAsync(request, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("inventory-valuation")]
    public async Task<ActionResult<List<InventoryValuationReportRowDto>>> GetInventoryValuation(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? companyId)
    {
        var result = await _reportingService.GetInventoryValuationReportAsync(branchId, companyId, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("gst-summary")]
    public async Task<ActionResult<GstSummaryReportDto>> GetGstSummary(
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? companyId)
    {
        var result = await _reportingService.GetGstSummaryReportAsync(branchId, fromDate, toDate, companyId, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("outstanding")]
    public async Task<ActionResult<OutstandingReportDto>> GetOutstanding()
    {
        var result = await _reportingService.GetOutstandingReportAsync(HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("export/sales-csv")]
    public async Task<IActionResult> ExportSalesCsv([FromQuery] SalesReportFilterRequest request)
    {
        var bytes = await _reportingService.ExportSalesReportCsvAsync(request, HttpContext.RequestAborted);
        var filename = $"sales-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }

    [HttpGet("export/inventory-csv")]
    public async Task<IActionResult> ExportInventoryCsv([FromQuery] Guid? branchId, [FromQuery] Guid? companyId)
    {
        var bytes = await _reportingService.ExportInventoryValuationCsvAsync(branchId, companyId, HttpContext.RequestAborted);
        var filename = $"inventory-valuation-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
        return File(bytes, "text/csv; charset=utf-8", filename);
    }
}
