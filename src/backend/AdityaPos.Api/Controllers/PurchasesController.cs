using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class PurchasesController : ControllerBase
{
    private readonly IPurchaseService _purchaseService;
    private readonly ICurrentUserService _currentUserService;

    public PurchasesController(IPurchaseService purchaseService, ICurrentUserService currentUserService)
    {
        _purchaseService = purchaseService;
        _currentUserService = currentUserService;
    }

    // Purchase Orders
    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders([FromQuery] Guid? branchId, [FromQuery] PurchaseOrderStatus? status)
    {
        var orders = await _purchaseService.GetPurchaseOrdersAsync(branchId, status);
        return Ok(orders);
    }

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id)
    {
        try
        {
            var order = await _purchaseService.GetPurchaseOrderByIdAsync(id);
            return Ok(order);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CreatePurchaseOrderRequest request)
    {
        try
        {
            var created = await _purchaseService.CreatePurchaseOrderAsync(request);
            return CreatedAtAction(nameof(GetOrder), new { id = created.Id }, created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("orders/{id:guid}/approve")]
    public async Task<IActionResult> ApproveOrder(Guid id)
    {
        try
        {
            var approved = await _purchaseService.ApprovePurchaseOrderAsync(id);
            return Ok(approved);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Purchase Receipts (Goods Inward)
    [HttpGet("receipts")]
    public async Task<IActionResult> GetReceipts([FromQuery] Guid? branchId)
    {
        var receipts = await _purchaseService.GetPurchaseReceiptsAsync(branchId);
        return Ok(receipts);
    }

    [HttpGet("receipts/{id:guid}")]
    public async Task<IActionResult> GetReceipt(Guid id)
    {
        try
        {
            var receipt = await _purchaseService.GetPurchaseReceiptByIdAsync(id);
            return Ok(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("receipts")]
    public async Task<IActionResult> CreateReceipt([FromBody] CreatePurchaseReceiptRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var created = await _purchaseService.CreatePurchaseReceiptAsync(request, userId);
            return CreatedAtAction(nameof(GetReceipt), new { id = created.Id }, created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Supplier Returns
    [HttpGet("returns")]
    public async Task<IActionResult> GetReturns([FromQuery] Guid? branchId)
    {
        var returns = await _purchaseService.GetSupplierReturnsAsync(branchId);
        return Ok(returns);
    }

    [HttpPost("returns")]
    public async Task<IActionResult> CreateReturn([FromBody] CreateSupplierReturnRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var created = await _purchaseService.CreateSupplierReturnAsync(request, userId);
            return Ok(created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
