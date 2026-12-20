using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentUserService _currentUserService;
    private readonly AppDbContext _context;
    private readonly IFeatureAccessService? _featureAccessService;
    private readonly AdityaPos.Infrastructure.Services.BulkStockPriceService? _bulkService;

    public InventoryController(
        IInventoryService inventoryService,
        ICurrentUserService currentUserService,
        AppDbContext context,
        IFeatureAccessService? featureAccessService = null,
        AdityaPos.Infrastructure.Services.BulkStockPriceService? bulkService = null)
    {
        _inventoryService = inventoryService;
        _currentUserService = currentUserService;
        _context = context;
        _featureAccessService = featureAccessService;
        _bulkService = bulkService;
    }

    private async Task<bool> CanAccessBranchAsync(Guid branchId)
    {
        if (_currentUserService.IsSuperAdmin)
            return true;

        if (_currentUserService.Roles.Any(r => r == "Platform Super Admin" || r == "Tenant Owner" || r == "Admin" || r == "Proprietor"))
            return true;

        var userId = _currentUserService.UserId;
        if (userId == null || userId == Guid.Empty)
            return false;

        if (_currentUserService.BranchId == branchId)
            return true;

        return await _context.UserBranchAccesses
            .AnyAsync(uba => uba.UserId == userId.Value && uba.BranchId == branchId);
    }

    [HttpGet("consolidated")]
    public async Task<IActionResult> GetConsolidatedStock(
        [FromQuery] Guid? companyId = null,
        [FromQuery] Guid? branchId = null,
        [FromQuery] string? search = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] bool onlyLowStock = false,
        [FromQuery] bool onlyOutOfStock = false)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();
        }

        var result = await _inventoryService.GetConsolidatedStockAsync(
            companyId, branchId, search, categoryId, onlyLowStock, onlyOutOfStock);
        return Ok(result);
    }

    [HttpGet("stock-details")]
    public async Task<IActionResult> GetProductStockDetails(
        [FromQuery] Guid productVariantId,
        [FromQuery] Guid? branchId = null)
    {
        if (productVariantId == Guid.Empty)
            return BadRequest(new { message = "Product variant ID is required." });

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();

            var details = await _inventoryService.GetProductStockDetailsAsync(branchId.Value, productVariantId);
            if (details == null)
                return NotFound(new { message = "Stock details not found for the requested branch and variant." });

            return Ok(details);
        }

        var targetBranchId = _currentUserService.BranchId;
        if (!targetBranchId.HasValue || targetBranchId.Value == Guid.Empty)
        {
            var userId = _currentUserService.UserId;
            if (userId.HasValue && userId.Value != Guid.Empty)
            {
                var access = await _context.UserBranchAccesses.FirstOrDefaultAsync(u => u.UserId == userId.Value);
                if (access != null) targetBranchId = access.BranchId;
            }
        }

        if (targetBranchId.HasValue && targetBranchId.Value != Guid.Empty)
        {
            var details = await _inventoryService.GetProductStockDetailsAsync(targetBranchId.Value, productVariantId);
            if (details != null) return Ok(details);
        }

        var anyStock = await _context.BranchStocks.FirstOrDefaultAsync(s => s.ProductVariantId == productVariantId);
        if (anyStock != null)
        {
            var details = await _inventoryService.GetProductStockDetailsAsync(anyStock.BranchId, productVariantId);
            if (details != null) return Ok(details);
        }

        return NotFound(new { message = "Stock details not found for the requested variant." });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetInventorySummary(
        [FromQuery] Guid? companyId = null,
        [FromQuery] Guid? branchId = null)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();
        }

        var summary = await _inventoryService.GetInventorySummaryAsync(companyId, branchId);
        return Ok(summary);
    }

    [HttpGet("stock-levels")]
    public async Task<IActionResult> GetStockLevels(
        [FromQuery] Guid branchId,
        [FromQuery] string? search = null,
        [FromQuery] bool onlyLowStock = false)
    {
        if (branchId == Guid.Empty)
            return BadRequest(new { message = "Branch ID is required to fetch stock levels." });

        if (!await CanAccessBranchAsync(branchId))
            return Forbid();

        var stocks = await _inventoryService.GetBranchStockLevelsAsync(branchId, search, onlyLowStock);
        return Ok(stocks);
    }

    [HttpGet("ledger")]
    public async Task<IActionResult> GetStockLedger(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productVariantId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] StockTransactionType? transactionType)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();
        }

        var ledger = await _inventoryService.GetStockLedgerAsync(branchId, productVariantId, fromDate, toDate, transactionType, companyId);
        return Ok(ledger);
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetStockAlerts([FromQuery] Guid? branchId)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();
        }

        var alerts = await _inventoryService.GetStockAlertsAsync(branchId);
        return Ok(alerts);
    }

    [HttpGet("bulk-update/export")]
    public async Task<IActionResult> ExportBulkQtyPriceTemplate(
        [FromQuery] Guid? branchId = null,
        [FromQuery] Guid? companyId = null,
        [FromQuery] string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty && !await CanAccessBranchAsync(branchId.Value))
            return Forbid();

        if (_bulkService == null)
            return StatusCode(500, new { message = "Bulk export service is not registered." });

        try
        {
            var (bytes, contentType, fileName) = await _bulkService.ExportAsync(branchId, companyId, format, cancellationToken);
            return File(bytes, contentType, fileName);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("bulk-update/import")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> ImportBulkQtyPrice(
        IFormFile file,
        [FromForm] Guid? defaultBranchId = null,
        [FromForm] string defaultGstMode = "Inclusive",
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Please select an Excel (.xlsx / .xls) or CSV file to upload." });

        if (defaultBranchId.HasValue && defaultBranchId.Value != Guid.Empty && !await CanAccessBranchAsync(defaultBranchId.Value))
            return Forbid();

        if (_bulkService == null)
            return StatusCode(500, new { message = "Bulk import service is not registered." });

        try
        {
            if (_featureAccessService != null && _currentUserService.TenantId.HasValue)
            {
                await _featureAccessService.EnsureEnabledAsync(_currentUserService.TenantId.Value, defaultBranchId, "inventory.adjust", cancellationToken);
            }

            using var stream = file.OpenReadStream();
            var result = await _bulkService.ImportAsync(
                stream,
                file.FileName,
                defaultBranchId,
                defaultGstMode,
                _currentUserService.UserId,
                cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Failed to import Excel file: {ex.Message}" });
        }
    }

    [HttpGet("adjustments")]
    public async Task<IActionResult> GetStockAdjustments([FromQuery] Guid? branchId)
    {
        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            if (!await CanAccessBranchAsync(branchId.Value))
                return Forbid();
        }

        var adjustments = await _inventoryService.GetStockAdjustmentsAsync(branchId);
        return Ok(adjustments);
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> CreateStockAdjustment([FromBody] CreateStockAdjustmentRequest request)
    {
        if (request.BranchId == Guid.Empty)
            return BadRequest(new { message = "Branch ID is required for stock adjustment." });

        if (!await CanAccessBranchAsync(request.BranchId))
            return Forbid();

        if (request.Items == null || !request.Items.Any())
            return BadRequest(new { message = "At least one item is required for stock adjustment." });

        if (string.IsNullOrWhiteSpace(request.Notes) && request.Reason == StockAdjustmentReason.Other)
            return BadRequest(new { message = "Notes / justification are mandatory when adjustment reason is 'Other'." });

        try
        {
            if (_featureAccessService != null && _currentUserService.TenantId.HasValue)
            {
                await _featureAccessService.EnsureEnabledAsync(_currentUserService.TenantId.Value, request.BranchId, "inventory.adjust");
            }
            var userId = _currentUserService.UserId;
            var created = await _inventoryService.CreateStockAdjustmentAsync(request, userId);
            return Ok(created);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("transfers")]
    public async Task<IActionResult> GetStockTransfers(
        [FromQuery] Guid? branchId,
        [FromQuery] StockTransferStatus? status,
        [FromQuery] TransferType? transferType,
        [FromQuery] Guid? companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var transfers = await _inventoryService.GetStockTransfersAsync(branchId, status, transferType, companyId, fromDate, toDate);
        return Ok(transfers);
    }

    [HttpGet("transfers/reports/in-transit")]
    public async Task<IActionResult> GetInTransitReport(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId)
    {
        var report = await _inventoryService.GetInTransitReportAsync(companyId, branchId);
        return Ok(report);
    }

    [HttpGet("transfers/reports/discrepancies")]
    public async Task<IActionResult> GetTransferDiscrepancyReport(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId)
    {
        var report = await _inventoryService.GetTransferDiscrepancyReportAsync(companyId, branchId);
        return Ok(report);
    }

    [HttpGet("transfers/{id:guid}")]
    public async Task<IActionResult> GetStockTransferById(Guid id)
    {
        try
        {
            var transfer = await _inventoryService.GetStockTransferByIdAsync(id);
            return Ok(transfer);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("transfers/{id:guid}/document")]
    public async Task<IActionResult> GetStockTransferDocument(Guid id)
    {
        try
        {
            var doc = await _inventoryService.GetStockTransferDocumentAsync(id);
            return Ok(doc);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("transfers")]
    public async Task<IActionResult> CreateStockTransfer([FromBody] CreateStockTransferRequest request)
    {
        try
        {
            if (!await CanAccessBranchAsync(request.SourceBranchId))
                return Forbid();

            var userId = _currentUserService.UserId;
            var created = await _inventoryService.CreateStockTransferAsync(request, userId);
            return Ok(created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/request")]
    public async Task<IActionResult> RequestStockTransfer(Guid id)
    {
        try
        {
            var transfer = await _inventoryService.GetStockTransferByIdAsync(id);
            if (!await CanAccessBranchAsync(transfer.SourceBranchId))
                return Forbid();

            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.RequestStockTransferAsync(id, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/approve")]
    public async Task<IActionResult> ApproveStockTransfer(Guid id)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.ApproveStockTransferAsync(id, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/reject")]
    public async Task<IActionResult> RejectStockTransfer(Guid id, [FromBody] RejectStockTransferRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.RejectStockTransferAsync(id, request.Reason, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/dispatch")]
    public async Task<IActionResult> DispatchStockTransfer(Guid id, [FromBody] DispatchStockTransferRequest? request)
    {
        try
        {
            var transfer = await _inventoryService.GetStockTransferByIdAsync(id);
            if (!await CanAccessBranchAsync(transfer.SourceBranchId))
                return Forbid();

            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.DispatchStockTransferAsync(id, request, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/receive")]
    public async Task<IActionResult> ReceiveStockTransfer(Guid id, [FromBody] ReceiveStockTransferRequest? request)
    {
        try
        {
            var transfer = await _inventoryService.GetStockTransferByIdAsync(id);
            if (!await CanAccessBranchAsync(transfer.DestinationBranchId))
                return Forbid();

            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.ReceiveStockTransferAsync(id, request, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/cancel")]
    public async Task<IActionResult> CancelStockTransfer(Guid id, [FromBody] CancelStockTransferRequest request)
    {
        try
        {
            var transfer = await _inventoryService.GetStockTransferByIdAsync(id);
            if (!await CanAccessBranchAsync(transfer.SourceBranchId))
                return Forbid();

            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.CancelStockTransferAsync(id, request.Reason, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("transfers/{id:guid}/resolve-discrepancy")]
    public async Task<IActionResult> ResolveTransferDiscrepancy(Guid id, [FromBody] ResolveTransferDiscrepancyRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var updated = await _inventoryService.ResolveTransferDiscrepancyAsync(id, request, userId);
            return Ok(updated);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("stock-counts")]
    public async Task<IActionResult> GetStockCounts([FromQuery] Guid? branchId)
    {
        var counts = await _inventoryService.GetStockCountsAsync(branchId);
        return Ok(counts);
    }

    [HttpPost("stock-counts")]
    public async Task<IActionResult> CreateStockCount([FromBody] CreateStockCountRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var created = await _inventoryService.CreateStockCountAsync(request, userId);
            return Ok(created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("stock-counts/{id:guid}/reconcile")]
    public async Task<IActionResult> ReconcileStockCount(Guid id)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var reconciled = await _inventoryService.ReconcileStockCountAsync(id, userId);
            return Ok(reconciled);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
