using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ICustomerReceivableService _arService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IGstinVerificationService? _gstinService;

    public CustomersController(
        ICustomerService customerService,
        ICustomerReceivableService arService,
        ICurrentUserService currentUserService,
        IGstinVerificationService? gstinService = null)
    {
        _customerService = customerService ?? throw new ArgumentNullException(nameof(customerService));
        _arService = arService ?? throw new ArgumentNullException(nameof(arService));
        _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
        _gstinService = gstinService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCustomers([FromQuery] string? search, [FromQuery] Guid? companyId)
    {
        try
        {
            var list = await _customerService.GetCustomersAsync(search, companyId);
            return Ok(list);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCustomer(Guid id)
    {
        try
        {
            var customer = await _customerService.GetCustomerByIdAsync(id);
            return Ok(customer);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request)
    {
        try
        {
            var created = await _customerService.CreateCustomerAsync(request);
            return CreatedAtAction(nameof(GetCustomer), new { id = created.Id }, created);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] UpdateCustomerRequest request)
    {
        try
        {
            var updated = await _customerService.UpdateCustomerAsync(id, request);
            return Ok(updated);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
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

    // ==========================================
    // GSTIN VERIFICATION & CREDIT DIAGNOSTICS (PHASE 13)
    // ==========================================

    [HttpPost("gstin/verify")]
    [EnableRateLimiting("GstinLookupLimiter")]
    public async Task<IActionResult> VerifyGstin([FromBody] VerifyGstinRequest request, CancellationToken cancellationToken)
    {
        if (_gstinService == null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "GSTIN verification service is not registered." });

        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "Authenticated user context is required." });

        try
        {
            var result = await _gstinService.VerifyGstinAsync(request, userId, cancellationToken);
            if (!_currentUserService.IsSuperAdmin)
            {
                result.CreditsRemaining = null;
            }
            var httpStatus = result.HttpStatusCode is >= 200 and < 600 ? result.HttpStatusCode : StatusCodes.Status200OK;
            return StatusCode(httpStatus, result);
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
    }

    [HttpGet("gstin/credits")]
    public async Task<IActionResult> GetGstinCreditsDiagnostics(
        [FromQuery] bool includeUsageStats = false,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsSuperAdmin)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Developer Super Admin authorization is required to view GSTIN API credit diagnostics." });

        if (_gstinService == null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "GSTIN verification service is not registered." });

        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "Authenticated user context is required." });

        try
        {
            var diagnostics = await _gstinService.GetIntegrationDiagnosticsAsync(userId, includeUsageStats, cancellationToken);
            return Ok(diagnostics);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPut("gstin/settings")]
    public async Task<IActionResult> UpdateGstinSettings(
        [FromBody] UpdateGstinIntegrationSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsSuperAdmin)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Developer Super Admin authorization is required to modify GSTIN API settings." });

        if (_gstinService == null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "GSTIN verification service is not registered." });

        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "Authenticated user context is required." });

        try
        {
            var updated = await _gstinService.UpdateIntegrationSettingsAsync(request, userId, cancellationToken);
            return Ok(updated);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/gstin/history")]
    public async Task<IActionResult> GetCustomerGstinHistory(
        Guid id,
        [FromQuery] Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        if (_gstinService == null)
            return Ok(new List<GstinVerificationHistoryDto>());

        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "Authenticated user context is required." });

        try
        {
            var history = await _gstinService.GetCustomerVerificationHistoryAsync(id, companyId, userId, cancellationToken);
            if (!_currentUserService.IsSuperAdmin)
            {
                foreach (var h in history) h.CreditsRemaining = null;
            }
            return Ok(history);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("gstin/history")]
    public async Task<IActionResult> GetCompanyGstinHistory(
        [FromQuery] Guid? companyId = null,
        [FromQuery] string? gstin = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        if (_gstinService == null)
            return Ok(new List<GstinVerificationHistoryDto>());

        var userId = _currentUserService.UserId ?? Guid.Empty;
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "Authenticated user context is required." });

        try
        {
            var history = await _gstinService.GetCompanyVerificationHistoryAsync(companyId, gstin, userId, limit, cancellationToken);
            if (!_currentUserService.IsSuperAdmin)
            {
                foreach (var h in history) h.CreditsRemaining = null;
            }
            return Ok(history);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    // ==========================================
    // ACCOUNTS RECEIVABLE ENDPOINTS
    // ==========================================

    [HttpGet("{id:guid}/ar-summary")]
    public async Task<IActionResult> GetCustomerArSummary(Guid id)
    {
        try
        {
            var summary = await _arService.GetCustomerArSummaryAsync(id);
            return Ok(summary);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}/ledger")]
    public async Task<IActionResult> GetCustomerLedger(
        Guid id,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId)
    {
        var entries = await _arService.GetCustomerLedgerAsync(id, fromDate, toDate, companyId, branchId);
        return Ok(entries);
    }

    [HttpGet("{id:guid}/invoices/outstanding")]
    public async Task<IActionResult> GetCustomerOutstandingInvoices(
        Guid id,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId)
    {
        var invoices = await _arService.GetCustomerOutstandingInvoicesAsync(id, companyId, branchId);
        return Ok(invoices);
    }

    [HttpGet("{id:guid}/statement")]
    public async Task<IActionResult> GetCustomerStatement(
        Guid id,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] bool lifetime = false)
    {
        try
        {
            var statement = await _arService.GetCustomerStatementAsync(id, companyId, startDate, endDate, branchId, lifetime);
            return Ok(statement);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}/credit-config")]
    public async Task<IActionResult> UpdateCustomerCreditConfig(
        Guid id,
        [FromBody] UpdateCustomerCreditConfigRequest request)
    {
        try
        {
            var updated = await _arService.UpdateCustomerCreditConfigAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("payments")]
    public async Task<IActionResult> RecordCustomerPayment([FromBody] RecordCustomerPaymentRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var payment = await _arService.RecordCustomerPaymentAsync(request, userId);
            return CreatedAtAction(nameof(GetCustomerPayment), new { paymentId = payment.Id }, payment);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("payments/{paymentId:guid}")]
    public async Task<IActionResult> GetCustomerPayment(Guid paymentId)
    {
        try
        {
            var payment = await _arService.GetCustomerPaymentByIdAsync(paymentId);
            return Ok(payment);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetCustomerPayments(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] CustomerPaymentStatus? status)
    {
        var payments = await _arService.GetCustomerPaymentsAsync(customerId, companyId, branchId, fromDate, toDate, status);
        return Ok(payments);
    }

    [HttpPost("payments/{paymentId:guid}/reverse")]
    public async Task<IActionResult> ReverseCustomerPayment(
        Guid paymentId,
        [FromBody] ReverseCustomerPaymentRequest request)
    {
        try
        {
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var reversed = await _arService.ReverseCustomerPaymentAsync(paymentId, request, userId);
            return Ok(reversed);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("ar/dashboard")]
    public async Task<IActionResult> GetArDashboard(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId)
    {
        var dashboard = await _arService.GetArDashboardAsync(companyId, branchId);
        return Ok(dashboard);
    }

    [HttpGet("ar/aging-report")]
    public async Task<IActionResult> GetReceivablesAgingReport(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? asOfDate)
    {
        var report = await _arService.GetReceivablesAgingReportAsync(companyId, branchId, asOfDate);
        return Ok(report);
    }
}
