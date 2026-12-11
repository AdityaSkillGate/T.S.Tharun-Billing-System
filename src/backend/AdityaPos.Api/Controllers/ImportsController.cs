using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Import;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ImportsController : ControllerBase
{
    private readonly IExcelImportService _importService;
    private readonly ICurrentUserService _currentUserService;
    private readonly AppDbContext _context;

    public ImportsController(
        IExcelImportService importService,
        ICurrentUserService currentUserService,
        AppDbContext context)
    {
        _importService = importService;
        _currentUserService = currentUserService;
        _context = context;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ImportPreviewDto>> UploadFile(
        IFormFile file,
        [FromForm] ImportType importType = ImportType.ProductMaster,
        [FromForm] Guid? branchId = null)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "Please select an Excel or CSV file to upload." });
        }

        const long maxFileSizeBytes = 15 * 1024 * 1024; // 15MB limit
        if (file.Length > maxFileSizeBytes)
        {
            return BadRequest(new { message = "File size exceeds the 15 MB limit." });
        }

        var fileName = Path.GetFileName(file.FileName);
        var ext = Path.GetExtension(fileName).ToLower();
        if (ext != ".xlsx" && ext != ".xls" && ext != ".csv")
        {
            return BadRequest(new { message = "Only .xlsx, .xls, and .csv files are supported." });
        }

        try
        {
            var preview = await _importService.UploadAndStageAsync(tenantId.Value, file, importType, branchId);
            return Ok(preview);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id}/preview")]
    public async Task<ActionResult<ImportPreviewDto>> GetPreview(Guid id)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        try
        {
            var preview = await _importService.GetJobPreviewAsync(tenantId.Value, id);
            return Ok(preview);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("execute")]
    public async Task<ActionResult<ImportResultDto>> ExecuteImport([FromBody] ExecuteImportRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var result = await _importService.ExecuteImportAsync(tenantId.Value, request, _currentUserService.UserId);
        return Ok(result);
    }

    [HttpGet("history")]
    public async Task<ActionResult<IEnumerable<ImportJobSummaryDto>>> GetImportHistory()
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var jobs = await _context.ImportJobs
            .Where(j => j.TenantId == tenantId.Value)
            .OrderByDescending(j => j.CreatedAt)
            .Take(20)
            .Select(j => new ImportJobSummaryDto
            {
                Id = j.Id,
                Type = j.Type,
                FileName = j.FileName,
                Status = j.Status,
                TotalRows = j.TotalRows,
                ValidRows = j.ValidRows,
                ErrorRows = j.ErrorRows,
                UpdateExistingRecords = j.UpdateExistingRecords,
                CreatedAt = j.CreatedAt,
                CompletedAt = j.CompletedAt,
                SummaryNotes = j.SummaryNotes
            })
            .ToListAsync();

        return Ok(jobs);
    }

    [HttpGet("templates")]
    [AllowAnonymous]
    public IActionResult DownloadTemplate([FromQuery] ImportType type = ImportType.ProductMaster, [FromQuery] string format = "xlsx")
    {
        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csvBytes = _importService.GenerateTemplateCsv(type);
            return File(csvBytes, "text/csv", $"{type}_Template.csv");
        }

        var xlsxBytes = _importService.GenerateTemplateXlsx(type);
        const string xlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        return File(xlsxBytes, xlsxMime, $"{type}_Template.xlsx");
    }
}
