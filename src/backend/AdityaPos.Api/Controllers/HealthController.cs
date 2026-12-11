using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _context;

    public HealthController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [Route("/health")]
    [Route("/api/v1/health")]
    public async Task<IActionResult> GetHealth()
    {
        var dbStatus = "Unknown";
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();
            dbStatus = canConnect ? "Healthy" : "Unhealthy";
        }
        catch (Exception)
        {
            dbStatus = "Unhealthy";
        }

        var isHealthy = dbStatus == "Healthy";
        return Ok(new
        {
            status = isHealthy ? "Healthy" : "Degraded",
            service = "Aditya POS Web API",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            database = dbStatus
        });
    }
}
