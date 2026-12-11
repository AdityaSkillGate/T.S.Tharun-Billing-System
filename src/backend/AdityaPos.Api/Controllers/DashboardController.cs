using AdityaPos.Core.DTOs;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public DashboardController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet("metrics")]
    public async Task<ActionResult<OwnerDashboardMetricsDto>> GetMetrics([FromQuery] Guid? branchId, [FromQuery] Guid? companyId)
    {
        var result = await _reportingService.GetOwnerDashboardMetricsAsync(branchId, companyId, HttpContext.RequestAborted);
        return Ok(result);
    }
}
