using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class SuppliersController : ControllerBase
{
    private readonly IPurchaseService _purchaseService;
    private readonly ISupplierPayableService _payableService;
    private readonly ICurrentUserService _currentUserService;

    public SuppliersController(
        IPurchaseService purchaseService,
        ISupplierPayableService payableService,
        ICurrentUserService currentUserService)
    {
        _purchaseService = purchaseService;
        _payableService = payableService;
        _currentUserService = currentUserService;
    }

    // ==========================================
    // SUPPLIER CRUD (EXISTING)
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> GetSuppliers([FromQuery] string? search, [FromQuery] bool activeOnly = true)
    {
        var suppliers = await _purchaseService.GetSuppliersAsync(search, activeOnly);
        return Ok(suppliers);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSupplier(Guid id)
    {
        try
        {
            var supplier = await _purchaseService.GetSupplierByIdAsync(id);
            return Ok(supplier);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierRequest request)
    {
        try
        {
            var created = await _purchaseService.CreateSupplierAsync(request);
            return CreatedAtAction(nameof(GetSupplier), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] UpdateSupplierRequest request)
    {
        try
        {
            var updated = await _purchaseService.UpdateSupplierAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Legacy simple payment endpoints (preserved for backwards compatibility)
    [HttpPost("{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordSupplierPaymentRequest request)
    {
        try
        {
            request.SupplierId = id;
            var payment = await _purchaseService.RecordSupplierPaymentAsync(request);
            return Ok(payment);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<IActionResult> GetPayments(Guid id)
    {
        var payments = await _purchaseService.GetSupplierPaymentsAsync(id);
        return Ok(payments);
    }

    // ==========================================
    // ACCOUNTS PAYABLE (AP) ENDPOINTS
    // ==========================================

    [HttpGet("ap/dashboard")]
    public async Task<IActionResult> GetApDashboard()
    {
        try
        {
            var dashboard = await _payableService.GetApDashboardAsync();
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("ap/summaries")]
    public async Task<IActionResult> GetSummaries([FromQuery] string? search, [FromQuery] Guid? companyId, [FromQuery] bool activeOnly = true)
    {
        try
        {
            var summaries = await _payableService.GetSupplierSummariesAsync(search, companyId, activeOnly);
            return Ok(summaries);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/ap-summary")]
    public async Task<IActionResult> GetSupplierApSummary(Guid id, [FromQuery] Guid? companyId)
    {
        try
        {
            var summary = await _payableService.GetSupplierApSummaryByIdAsync(id, companyId);
            return Ok(summary);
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

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] SupplierInvoiceStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            var invoices = await _payableService.GetInvoicesAsync(supplierId, companyId, branchId, status, fromDate, toDate);
            return Ok(invoices);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id)
    {
        try
        {
            var invoice = await _payableService.GetInvoiceByIdAsync(id);
            return Ok(invoice);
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

    [HttpGet("{id:guid}/invoices/outstanding")]
    public async Task<IActionResult> GetOutstandingInvoices(Guid id, [FromQuery] Guid companyId)
    {
        try
        {
            if (companyId == Guid.Empty)
                return BadRequest(new { message = "CompanyId query parameter is mandatory for multi-company isolation." });

            var invoices = await _payableService.GetOutstandingInvoicesAsync(id, companyId);
            return Ok(invoices);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> PostInvoice([FromBody] CreateSupplierInvoiceRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var invoice = await _payableService.PostSupplierInvoiceAsync(request, userId);
            return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("invoices/from-receipt/{receiptId:guid}")]
    public async Task<IActionResult> PostInvoiceFromReceipt(
        Guid receiptId,
        [FromQuery] string? invoiceNumber,
        [FromQuery] DateTime? dueDate)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var invoice = await _payableService.PostSupplierInvoiceFromReceiptAsync(receiptId, invoiceNumber, dueDate, userId);
            return Ok(invoice);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments(
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] SupplierPaymentStatus? status)
    {
        try
        {
            var payments = await _payableService.GetPaymentsAsync(supplierId, companyId, branchId, status);
            return Ok(payments);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("payments/{id:guid}")]
    public async Task<IActionResult> GetPayment(Guid id)
    {
        try
        {
            var payment = await _payableService.GetPaymentByIdAsync(id);
            return Ok(payment);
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

    [HttpPost("payments")]
    public async Task<IActionResult> RecordPaymentVoucher([FromBody] RecordSupplierPaymentVoucherRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var payment = await _payableService.RecordPaymentVoucherAsync(request, userId);
            return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("payments/{id:guid}/reverse")]
    public async Task<IActionResult> ReversePayment(Guid id, [FromBody] ReverseSupplierPaymentRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var payment = await _payableService.ReversePaymentAsync(id, request, userId);
            return Ok(payment);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("payments/allocate-advance")]
    public async Task<IActionResult> AllocateAdvance([FromBody] AllocateSupplierAdvanceRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var alloc = await _payableService.AllocateAdvanceAsync(request, userId);
            return Ok(alloc);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/ledger")]
    public async Task<IActionResult> GetLedger(
        Guid id,
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            if (companyId == Guid.Empty)
                return BadRequest(new { message = "CompanyId is mandatory for multi-company AP isolation." });

            var ledger = await _payableService.GetPayableLedgerAsync(id, companyId, fromDate, toDate);
            return Ok(ledger);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/statement")]
    public async Task<IActionResult> GetStatement(
        Guid id,
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            if (companyId == Guid.Empty)
                return BadRequest(new { message = "CompanyId is mandatory for multi-company AP isolation." });

            var statement = await _payableService.GetSupplierStatementAsync(new SupplierStatementRequest
            {
                SupplierId = id,
                CompanyId = companyId,
                FromDate = fromDate,
                ToDate = toDate
            });

            return Ok(statement);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("ap/aging-report")]
    public async Task<IActionResult> GetAgingReport([FromQuery] Guid? companyId, [FromQuery] DateTime? asOfDate)
    {
        try
        {
            var report = await _payableService.GetAgingReportAsync(companyId, asOfDate);
            return Ok(report);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("returns/{returnId:guid}/post-credit-note")]
    public async Task<IActionResult> PostReturnCreditNote(Guid returnId)
    {
        try
        {
            var userId = _currentUserService.UserId;
            var ledgerEntry = await _payableService.PostPurchaseReturnCreditNoteAsync(returnId, userId);
            return Ok(ledgerEntry);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
