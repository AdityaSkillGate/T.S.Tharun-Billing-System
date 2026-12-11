using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReconciliationController : ControllerBase
{
    private readonly IReconciliationService _reconciliationService;
    private readonly ICurrentUserService _currentUserService;

    public ReconciliationController(
        IReconciliationService reconciliationService,
        ICurrentUserService currentUserService)
    {
        _reconciliationService = reconciliationService;
        _currentUserService = currentUserService;
    }

    [HttpPost("run")]
    public async Task<IActionResult> StartRun([FromBody] StartReconciliationRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var result = await _reconciliationService.ExecuteReconciliationRunAsync(request, userId);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while executing the reconciliation run.", details = ex.Message });
        }
    }

    [HttpGet("runs")]
    public async Task<IActionResult> GetRuns(
        [FromQuery] Guid? companyId = null,
        [FromQuery] Guid? branchId = null,
        [FromQuery] int limit = 20)
    {
        var runs = await _reconciliationService.GetReconciliationRunsAsync(companyId, branchId, limit);
        return Ok(runs);
    }

    [HttpGet("runs/{id:guid}")]
    public async Task<IActionResult> GetRunById(Guid id)
    {
        try
        {
            var run = await _reconciliationService.GetReconciliationRunByIdAsync(id);
            return Ok(run);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("runs/{id:guid}/results")]
    public async Task<IActionResult> GetResults(
        Guid id,
        [FromQuery] ReconciliationCategory? category = null,
        [FromQuery] ReconciliationSeverity? severity = null)
    {
        try
        {
            var results = await _reconciliationService.GetReconciliationResultsAsync(id, category, severity);
            return Ok(results);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] Guid? companyId = null)
    {
        var summary = await _reconciliationService.GetReconciliationSummaryAsync(companyId);
        return Ok(summary);
    }

    [HttpGet("compare")]
    public async Task<IActionResult> CompareRuns(
        [FromQuery] Guid baseRunId,
        [FromQuery] Guid compareRunId)
    {
        try
        {
            var comparison = await _reconciliationService.CompareReconciliationRunsAsync(baseRunId, compareRunId);
            return Ok(comparison);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("runs/{id:guid}/export")]
    public async Task<IActionResult> ExportRun(Guid id)
    {
        try
        {
            var bytes = await _reconciliationService.ExportReconciliationCsvAsync(id);
            var fileName = $"Reconciliation-Report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
