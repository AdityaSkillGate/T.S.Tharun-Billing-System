using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class EstimatesController : ControllerBase
{
    private readonly IEstimateService _estimateService;
    private readonly ICurrentUserService _currentUserService;

    public EstimatesController(
        IEstimateService estimateService,
        ICurrentUserService currentUserService)
    {
        _estimateService = estimateService ?? throw new ArgumentNullException(nameof(estimateService));
        _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    }

    private Guid RequireUserId() =>
        _currentUserService.UserId ?? throw new UnauthorizedAccessException("User identity is missing from token.");

    [HttpGet]
    public async Task<IActionResult> GetEstimates(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? customerId,
        [FromQuery] EstimateStatus? status,
        [FromQuery] string? search,
        [FromQuery] string? financialYear,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = "EstimateDate",
        [FromQuery] string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var result = await _estimateService.GetEstimatesAsync(
                companyId,
                branchId,
                customerId,
                status,
                search,
                financialYear,
                fromDate,
                toDate,
                page,
                pageSize,
                sortBy,
                sortDir,
                RequireUserId(),
                cancellationToken);
            return Ok(result);
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetEstimateById(Guid id, CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var dto = await _estimateService.GetEstimateByIdAsync(id, RequireUserId(), cancellationToken);
            return Ok(dto);
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateEstimate(
        [FromBody] CreateOrUpdateEstimateRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var created = await _estimateService.CreateEstimateAsync(request, RequireUserId(), cancellationToken);
            return CreatedAtAction(nameof(GetEstimateById), new { id = created.Id }, created);
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDraftEstimate(
        Guid id,
        [FromBody] CreateOrUpdateEstimateRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var updated = await _estimateService.UpdateDraftEstimateAsync(id, request, RequireUserId(), cancellationToken);
            return Ok(updated);
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteEstimate(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            await _estimateService.DeleteEstimateAsync(id, RequireUserId(), cancellationToken);
            return Ok(new { message = "Estimate deleted successfully." });
        });
    }

    [HttpPost("{id:guid}/send")]
    public async Task<IActionResult> MarkSent(
        Guid id,
        [FromBody] EstimateActionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var updated = await _estimateService.MarkSentAsync(id, request?.ReasonOrNotes, RequireUserId(), cancellationToken);
            return Ok(updated);
        });
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<IActionResult> AcceptEstimate(
        Guid id,
        [FromBody] EstimateActionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var updated = await _estimateService.AcceptEstimateAsync(id, request?.ReasonOrNotes, RequireUserId(), cancellationToken);
            return Ok(updated);
        });
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> RejectEstimate(
        Guid id,
        [FromBody] EstimateActionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var updated = await _estimateService.RejectEstimateAsync(id, request?.ReasonOrNotes, RequireUserId(), cancellationToken);
            return Ok(updated);
        });
    }

    [HttpPost("{id:guid}/expire")]
    public async Task<IActionResult> ExpireEstimate(
        Guid id,
        [FromBody] EstimateActionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var updated = await _estimateService.ExpireEstimateAsync(id, request?.ReasonOrNotes, RequireUserId(), cancellationToken);
            return Ok(updated);
        });
    }

    [HttpGet("{id:guid}/convert-preview")]
    public async Task<IActionResult> GetConversionPreview(Guid id, CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var preview = await _estimateService.GetConversionPreviewAsync(id, RequireUserId(), cancellationToken);
            return Ok(preview);
        });
    }

    [HttpPost("{id:guid}/convert")]
    public async Task<IActionResult> ConvertToInvoice(
        Guid id,
        [FromBody] ConvertEstimateToInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var converted = await _estimateService.ConvertToInvoiceAsync(id, request, RequireUserId(), cancellationToken);
            return Ok(converted);
        });
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetEstimateReports(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int expiringWithinDays = 7,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var report = await _estimateService.GetEstimateReportsAsync(
                companyId,
                branchId,
                fromDate,
                toDate,
                expiringWithinDays,
                RequireUserId(),
                cancellationToken);
            return Ok(report);
        });
    }

    [HttpGet("reports/export")]
    public async Task<IActionResult> ExportEstimatesReport(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(async () =>
        {
            var bytes = await _estimateService.ExportEstimatesReportAsync(
                companyId,
                branchId,
                fromDate,
                toDate,
                format,
                RequireUserId(),
                cancellationToken);

            var normalized = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase) ? "csv" : "xlsx";
            var contentType = normalized == "csv"
                ? "text/csv; charset=utf-8"
                : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            var fileName = $"estimates-report-{DateTime.UtcNow:yyyyMMdd-HHmm}.{normalized}";
            return File(bytes, contentType, fileName);
        });
    }

    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
