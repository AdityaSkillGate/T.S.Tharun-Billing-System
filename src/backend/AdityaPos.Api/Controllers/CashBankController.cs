using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/cash-bank")]
[Route("api/v1/cash-bank")]
[Authorize]
public class CashBankController : ControllerBase
{
    private readonly ICashBankService _cashBankService;

    public CashBankController(ICashBankService cashBankService)
    {
        _cashBankService = cashBankService;
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    // ==========================================
    // ACCOUNT CONFIGURATION
    // ==========================================

    [HttpGet("accounts")]
    public async Task<ActionResult<List<CashBankAccountDto>>> GetAccounts(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var results = await _cashBankService.GetAccountsAsync(companyId, branchId, includeInactive, cancellationToken);
        return Ok(results);
    }

    [HttpGet("accounts/{id:guid}")]
    public async Task<ActionResult<CashBankAccountDto>> GetAccountById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _cashBankService.GetAccountByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("accounts")]
    public async Task<ActionResult<CashBankAccountDto>> CreateAccount(
        [FromBody] CreateCashBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await _cashBankService.CreateAccountAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetAccountById), new { id = result.Id }, result);
    }

    [HttpPut("accounts/{id:guid}")]
    public async Task<ActionResult<CashBankAccountDto>> UpdateAccount(
        Guid id,
        [FromBody] UpdateCashBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _cashBankService.UpdateAccountAsync(id, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("accounts/ensure-defaults/{companyId:guid}")]
    public async Task<ActionResult> EnsureDefaultAccounts(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var count = await _cashBankService.EnsureDefaultAccountsAsync(companyId, cancellationToken);
        return Ok(new { message = "Default cash and bank accounts verified.", totalAccounts = count });
    }

    // ==========================================
    // TRANSACTION LEDGER & ADJUSTMENTS
    // ==========================================

    [HttpGet("transactions")]
    public async Task<ActionResult<List<CashBankTransactionDto>>> GetTransactions(
        [FromQuery] Guid accountId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty)
            return BadRequest(new { message = "AccountId parameter is required." });

        var results = await _cashBankService.GetTransactionsAsync(accountId, fromDate, toDate, limit, cancellationToken);
        return Ok(results);
    }

    [HttpPost("transactions/adjustment")]
    public async Task<ActionResult<CashBankTransactionDto>> CreateAdjustment(
        [FromBody] CreateBankAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.CreateBankAdjustmentAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    // ==========================================
    // INTERNAL TRANSFERS
    // ==========================================

    [HttpGet("transfers")]
    public async Task<ActionResult<List<InternalTransferDto>>> GetTransfers(
        [FromQuery] Guid companyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var results = await _cashBankService.GetInternalTransfersAsync(companyId, fromDate, toDate, limit, cancellationToken);
        return Ok(results);
    }

    [HttpPost("transfers")]
    public async Task<ActionResult<InternalTransferDto>> CreateTransfer(
        [FromBody] CreateInternalTransferRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.CreateInternalTransferAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("transfers/{id:guid}/cancel")]
    public async Task<ActionResult<InternalTransferDto>> CancelTransfer(
        Guid id,
        [FromBody] ReverseJournalEntryRequest cancelRequest,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.CancelInternalTransferAsync(id, cancelRequest.Reason, userId, cancellationToken);
        return Ok(result);
    }

    // ==========================================
    // STATEMENT IMPORT & RECONCILIATION
    // ==========================================

    [HttpPost("reconciliations/import-csv")]
    public async Task<ActionResult<BankStatementImportResultDto>> ImportCsv(
        [FromBody] BankStatementImportRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.ImportBankStatementCsvAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("reconciliations/start")]
    public async Task<ActionResult<BankReconciliationDto>> StartReconciliation(
        [FromBody] StartBankReconciliationRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.StartBankReconciliationAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("reconciliations")]
    public async Task<ActionResult<List<BankReconciliationDto>>> GetReconciliations(
        [FromQuery] Guid accountId,
        CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty)
            return BadRequest(new { message = "AccountId query parameter is required." });

        var results = await _cashBankService.GetBankReconciliationsAsync(accountId, cancellationToken);
        return Ok(results);
    }

    [HttpGet("reconciliations/{id:guid}")]
    public async Task<ActionResult<BankReconciliationDto>> GetReconciliationById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _cashBankService.GetBankReconciliationByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("reconciliations/match")]
    public async Task<ActionResult<BankReconciliationDto>> MatchTransaction(
        [FromBody] MatchTransactionRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.MatchTransactionAsync(request, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("reconciliations/{id:guid}/unmatch/{statementLineId:guid}")]
    public async Task<ActionResult<BankReconciliationDto>> UnmatchTransaction(
        Guid id,
        Guid statementLineId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.UnmatchTransactionAsync(id, statementLineId, userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("reconciliations/{id:guid}/complete")]
    public async Task<ActionResult<BankReconciliationDto>> CompleteReconciliation(
        Guid id,
        [FromBody] CompleteBankReconciliationRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId() ?? Guid.NewGuid();
        var result = await _cashBankService.CompleteBankReconciliationAsync(id, request, userId, cancellationToken);
        return Ok(result);
    }
}
