using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;
    private readonly ICurrentUserService _currentUserService;

    public SalesController(ISaleService saleService, ICurrentUserService currentUserService)
    {
        _saleService = saleService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    public async Task<IActionResult> CheckoutSale([FromBody] CheckoutSaleRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var sale = await _saleService.CheckoutSaleAsync(request, userId);
            return CreatedAtAction(nameof(GetSaleById), new { id = sale.Id }, sale);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSale(Guid id, [FromBody] CheckoutSaleRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var updated = await _saleService.UpdateSaleAsync(id, request, userId);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("hold")]
    public async Task<IActionResult> HoldSale([FromBody] CheckoutSaleRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var held = await _saleService.HoldSaleAsync(request, userId);
            return Ok(held);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("held")]
    public async Task<IActionResult> GetHeldSales([FromQuery] Guid branchId)
    {
        if (branchId == Guid.Empty)
            return BadRequest(new { message = "Branch ID is required." });

        var list = await _saleService.GetHeldSalesAsync(branchId);
        return Ok(list);
    }

    [HttpDelete("held/{id:guid}")]
    public async Task<IActionResult> DeleteHeldSale(Guid id)
    {
        var deleted = await _saleService.DeleteHeldSaleAsync(id);
        if (!deleted) return NotFound(new { message = "Held sale not found." });
        return Ok(new { message = "Held sale discarded successfully." });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSaleById(Guid id)
    {
        try
        {
            var sale = await _saleService.GetSaleByIdAsync(id);
            return Ok(sale);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("by-number/{invoiceNumber}")]
    public async Task<IActionResult> GetSaleByNumber(string invoiceNumber)
    {
        try
        {
            var sale = await _saleService.GetSaleByInvoiceNumberAsync(invoiceNumber);
            return Ok(sale);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetSalesHistory(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] DocumentType? docType,
        [FromQuery] SaleStatus? status,
        [FromQuery] string? search)
    {
        var list = await _saleService.GetSalesHistoryAsync(branchId, fromDate, toDate, docType, status, search, companyId);
        return Ok(list);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelSale(Guid id, [FromBody] CancelSaleRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var cancelled = await _saleService.CancelSaleAsync(id, request.Reason, userId);
            return Ok(cancelled);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("returns")]
    public async Task<IActionResult> CreateSalesReturn([FromBody] CreateSalesReturnRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var res = await _saleService.CreateSalesReturnAsync(request, userId, cancellationToken);
            return Ok(res);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("returns/process")]
    public async Task<IActionResult> ProcessReturnOrExchange([FromBody] CreateSalesReturnRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var res = await _saleService.ProcessReturnOrExchangeAsync(request, userId, cancellationToken);
            return Ok(res);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("returns")]
    public async Task<IActionResult> GetSalesReturns(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] SalesReturnSettlementType? settlementType,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var list = await _saleService.GetSalesReturnsAsync(
                companyId,
                branchId,
                fromDate,
                toDate,
                settlementType,
                search,
                userId,
                cancellationToken);
            return Ok(list);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    [HttpGet("returns/{id:guid}")]
    public async Task<IActionResult> GetSalesReturnById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var res = await _saleService.GetSalesReturnByIdAsync(id, userId, cancellationToken);
            return Ok(res);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }
}
