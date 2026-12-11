using System.Security.Claims;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/gl")]
[Route("api/v1/general-ledger")]
[Authorize]
public class GeneralLedgerController : ControllerBase
{
    private readonly IGeneralLedgerService _glService;

    public GeneralLedgerController(IGeneralLedgerService glService)
    {
        _glService = glService;
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    // ==========================================
    // CHART OF ACCOUNTS ENDPOINTS
    // ==========================================

    [HttpGet("accounts")]
    public async Task<ActionResult<ChartOfAccountsSummaryDto>> GetChartOfAccounts(
        [FromQuery] Guid companyId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var result = await _glService.GetChartOfAccountsAsync(companyId, includeInactive, cancellationToken);
        return Ok(result);
    }

    [HttpGet("accounts/{id:guid}")]
    public async Task<ActionResult<AccountDto>> GetAccountById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _glService.GetAccountByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("accounts")]
    public async Task<ActionResult<AccountDto>> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _glService.CreateAccountAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAccountById), new { id = result.Id }, result);
    }

    [HttpPut("accounts/{id:guid}")]
    public async Task<ActionResult<AccountDto>> UpdateAccount(
        Guid id,
        [FromBody] UpdateAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _glService.UpdateAccountAsync(id, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("accounts/ensure-defaults/{companyId:guid}")]
    public async Task<ActionResult> EnsureDefaultAccounts(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var count = await _glService.EnsureDefaultChartOfAccountsAsync(companyId, cancellationToken);
        return Ok(new { message = "Default chart of accounts verified.", totalAccounts = count });
    }

    // ==========================================
    // JOURNAL ENTRIES ENDPOINTS
    // ==========================================

    [HttpGet("journals")]
    public async Task<ActionResult<List<JournalEntryDto>>> GetJournalEntries(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] JournalStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var results = await _glService.GetJournalEntriesAsync(companyId, branchId, status, fromDate, toDate, limit, cancellationToken);
        return Ok(results);
    }

    [HttpGet("journals/{id:guid}")]
    public async Task<ActionResult<JournalEntryDto>> GetJournalEntryById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _glService.GetJournalEntryByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("journals")]
    public async Task<ActionResult<JournalEntryDto>> CreateJournalEntry(
        [FromBody] CreateJournalEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _glService.CreateDraftJournalEntryAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetJournalEntryById), new { id = result.Id }, result);
    }

    [HttpPost("journals/{id:guid}/post")]
    public async Task<ActionResult<JournalEntryDto>> PostDraftJournal(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _glService.PostDraftJournalEntryAsync(id, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("journals/{id:guid}/reverse")]
    public async Task<ActionResult<JournalEntryDto>> ReverseJournal(
        Guid id,
        [FromBody] ReverseJournalEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _glService.ReverseJournalEntryAsync(id, request.Reason, userId, cancellationToken);
        return Ok(result);
    }

    // ==========================================
    // GENERAL LEDGER REPORT & OPENING BALANCES
    // ==========================================

    [HttpGet("report")]
    public async Task<ActionResult<GeneralLedgerReportDto>> GetReport(
        [FromQuery] GeneralLedgerFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var report = await _glService.GetGeneralLedgerReportAsync(filter, cancellationToken);
        return Ok(report);
    }

    [HttpPost("opening-balances")]
    public async Task<ActionResult<JournalEntryDto>> PostOpeningBalances(
        [FromBody] PostOpeningBalancesRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _glService.PostOpeningBalancesAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    // ==========================================
    // OPERATIONAL MODULE INTEGRATION HOOKS
    // ==========================================

    [HttpPost("post-sale/{saleId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostSale(
        Guid saleId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostSaleInvoiceJournalAsync(saleId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("post-sales-return/{returnId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostSalesReturn(
        Guid returnId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostSalesReturnJournalAsync(returnId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("post-customer-payment/{paymentId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostCustomerPayment(
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostCustomerPaymentJournalAsync(paymentId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("post-supplier-invoice/{invoiceId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostSupplierInvoice(
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostSupplierInvoiceJournalAsync(invoiceId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("post-supplier-return/{returnId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostSupplierReturn(
        Guid returnId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostSupplierReturnJournalAsync(returnId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("post-supplier-payment/{paymentId:guid}")]
    public async Task<ActionResult<JournalEntryDto>> PostSupplierPayment(
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _glService.PostSupplierPaymentJournalAsync(paymentId, userId, cancellationToken);
        return Ok(result);
    }
}
