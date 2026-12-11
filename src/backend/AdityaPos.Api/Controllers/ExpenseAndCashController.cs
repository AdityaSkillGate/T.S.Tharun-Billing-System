using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/expense-cash")]
[Route("api/v1/expense-cash")]
[Authorize]
public class ExpenseAndCashController : ControllerBase
{
    private readonly IExpenseAndCashService _service;

    public ExpenseAndCashController(IExpenseAndCashService service)
    {
        _service = service;
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    // ==========================================
    // EXPENSE CATEGORIES
    // ==========================================

    [HttpGet("categories")]
    public async Task<ActionResult<List<ExpenseCategoryDto>>> GetCategories(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var categories = await _service.GetCategoriesAsync(companyId, branchId, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("categories/{id:guid}")]
    public async Task<ActionResult<ExpenseCategoryDto>> GetCategoryById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var category = await _service.GetCategoryByIdAsync(id, cancellationToken);
            return Ok(category);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("categories")]
    public async Task<ActionResult<ExpenseCategoryDto>> CreateCategory(
        [FromBody] CreateExpenseCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var category = await _service.CreateCategoryAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetCategoryById), new { id = category.Id }, category);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("categories/{id:guid}")]
    public async Task<ActionResult<ExpenseCategoryDto>> UpdateCategory(
        Guid id,
        [FromBody] UpdateExpenseCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var category = await _service.UpdateCategoryAsync(id, request, cancellationToken);
            return Ok(category);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("categories/ensure-defaults/{companyId:guid}")]
    public async Task<ActionResult<object>> EnsureDefaultCategories(
        Guid companyId,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var count = await _service.EnsureDefaultCategoriesAsync(companyId, branchId, cancellationToken);
        return Ok(new { message = $"{count} default expense categories initialized.", count });
    }

    // ==========================================
    // EXPENSE VOUCHERS
    // ==========================================

    [HttpGet("expenses")]
    public async Task<ActionResult<List<ExpenseVoucherDto>>> GetExpenses(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] ExpenseStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var expenses = await _service.GetExpensesAsync(companyId, branchId, categoryId, status, fromDate, toDate, limit, cancellationToken);
        return Ok(expenses);
    }

    [HttpGet("expenses/{id:guid}")]
    public async Task<ActionResult<ExpenseVoucherDto>> GetExpenseById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var expense = await _service.GetExpenseByIdAsync(id, cancellationToken);
            return Ok(expense);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("expenses")]
    public async Task<ActionResult<ExpenseVoucherDto>> CreateExpense(
        [FromBody] CreateExpenseVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.CreateExpenseAsync(request, userId.Value, cancellationToken);
            return CreatedAtAction(nameof(GetExpenseById), new { id = voucher.Id }, voucher);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("expenses/{id:guid}")]
    public async Task<ActionResult<ExpenseVoucherDto>> UpdateExpense(
        Guid id,
        [FromBody] UpdateExpenseVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.UpdateExpenseAsync(id, request, userId.Value, cancellationToken);
            return Ok(voucher);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("expenses/{id:guid}/submit")]
    public async Task<ActionResult<ExpenseVoucherDto>> SubmitExpense(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.SubmitExpenseAsync(id, userId.Value, cancellationToken);
            return Ok(voucher);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("expenses/{id:guid}/approve")]
    public async Task<ActionResult<ExpenseVoucherDto>> ApproveAndPostExpense(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.ApproveAndPostExpenseAsync(id, userId.Value, cancellationToken);
            return Ok(voucher);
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

    [HttpPost("expenses/{id:guid}/reject")]
    public async Task<ActionResult<ExpenseVoucherDto>> RejectExpense(
        Guid id,
        [FromBody] RejectExpenseRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.RejectExpenseAsync(id, request, userId.Value, cancellationToken);
            return Ok(voucher);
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

    [HttpPost("expenses/{id:guid}/reverse")]
    public async Task<ActionResult<ExpenseVoucherDto>> ReverseExpense(
        Guid id,
        [FromBody] ReverseExpenseRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var voucher = await _service.ReverseExpenseAsync(id, request, userId.Value, cancellationToken);
            return Ok(voucher);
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

    // ==========================================
    // PETTY CASH FUNDS
    // ==========================================

    [HttpGet("petty-cash/funds")]
    public async Task<ActionResult<List<PettyCashFundDto>>> GetPettyCashFunds(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var funds = await _service.GetPettyCashFundsAsync(companyId, branchId, cancellationToken);
        return Ok(funds);
    }

    [HttpGet("petty-cash/funds/{id:guid}")]
    public async Task<ActionResult<PettyCashFundDto>> GetPettyCashFundById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var fund = await _service.GetPettyCashFundByIdAsync(id, cancellationToken);
            return Ok(fund);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("petty-cash/funds")]
    public async Task<ActionResult<PettyCashFundDto>> CreatePettyCashFund(
        [FromBody] CreatePettyCashFundRequest request,
        CancellationToken cancellationToken = default)
    {
        var fund = await _service.CreatePettyCashFundAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetPettyCashFundById), new { id = fund.Id }, fund);
    }

    [HttpPost("petty-cash/replenish")]
    public async Task<ActionResult<PettyCashTransactionDto>> ReplenishPettyCash(
        [FromBody] ReplenishPettyCashRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var tx = await _service.ReplenishPettyCashAsync(request, userId.Value, cancellationToken);
            return Ok(tx);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("petty-cash/funds/{fundId:guid}/transactions")]
    public async Task<ActionResult<List<PettyCashTransactionDto>>> GetPettyCashTransactions(
        Guid fundId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var txs = await _service.GetPettyCashTransactionsAsync(fundId, fromDate, toDate, limit, cancellationToken);
        return Ok(txs);
    }

    [HttpPost("petty-cash/counts")]
    public async Task<ActionResult<PettyCashCountDto>> RecordPettyCashCount(
        [FromBody] RecordPettyCashCountRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var count = await _service.RecordPettyCashCountAsync(request, userId.Value, cancellationToken);
            return Ok(count);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("petty-cash/funds/{fundId:guid}/counts")]
    public async Task<ActionResult<List<PettyCashCountDto>>> GetPettyCashCounts(
        Guid fundId,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var counts = await _service.GetPettyCashCountsAsync(fundId, limit, cancellationToken);
        return Ok(counts);
    }

    // ==========================================
    // DAILY BRANCH CLOSING & CASH DRAWER
    // ==========================================

    [HttpGet("daily-closing/preview")]
    public async Task<ActionResult<PreviewDailyClosingDto>> PreviewDailyClosing(
        [FromQuery] Guid companyId,
        [FromQuery] Guid branchId,
        [FromQuery] DateTime closingDate,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty || branchId == Guid.Empty)
            return BadRequest(new { message = "CompanyId and BranchId query parameters are required." });

        var preview = await _service.PreviewDailyClosingAsync(companyId, branchId, closingDate, cancellationToken);
        return Ok(preview);
    }

    [HttpPost("daily-closing/submit")]
    public async Task<ActionResult<DailyBranchClosingDto>> SubmitDailyClosing(
        [FromBody] SubmitDailyClosingRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var closing = await _service.SubmitDailyClosingAsync(request, userId.Value, cancellationToken);
            return Ok(closing);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("daily-closing/{id:guid}/reopen")]
    public async Task<ActionResult<DailyBranchClosingDto>> ReopenDailyClosing(
        Guid id,
        [FromBody] ReopenDailyClosingRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var closing = await _service.ReopenDailyClosingAsync(id, request, userId.Value, cancellationToken);
            return Ok(closing);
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

    [HttpGet("daily-closing")]
    public async Task<ActionResult<List<DailyBranchClosingDto>>> GetDailyClosings(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var closings = await _service.GetDailyClosingsAsync(companyId, branchId, fromDate, toDate, limit, cancellationToken);
        return Ok(closings);
    }

    [HttpGet("daily-closing/{id:guid}")]
    public async Task<ActionResult<DailyBranchClosingDto>> GetDailyClosingById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var closing = await _service.GetDailyClosingByIdAsync(id, cancellationToken);
            return Ok(closing);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("cash-drawer/action")]
    public async Task<ActionResult<CashDrawerAuditLogDto>> RecordCashDrawerAction(
        [FromBody] CashDrawerActionRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();

        try
        {
            var log = await _service.RecordCashDrawerActionAsync(request, userId.Value, cancellationToken);
            return Ok(log);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("cash-drawer/logs")]
    public async Task<ActionResult<List<CashDrawerAuditLogDto>>> GetCashDrawerAuditLogs(
        [FromQuery] Guid companyId,
        [FromQuery] Guid branchId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty || branchId == Guid.Empty)
            return BadRequest(new { message = "CompanyId and BranchId query parameters are required." });

        var logs = await _service.GetCashDrawerAuditLogsAsync(companyId, branchId, fromDate, toDate, limit, cancellationToken);
        return Ok(logs);
    }

    // ==========================================
    // REPORTS
    // ==========================================

    [HttpGet("reports/expenses-summary")]
    public async Task<ActionResult<ExpenseSummaryReportDto>> GetExpenseSummaryReport(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var report = await _service.GetExpenseSummaryReportAsync(companyId, branchId, fromDate, toDate, cancellationToken);
        return Ok(report);
    }

    [HttpGet("reports/cash-discrepancies")]
    public async Task<ActionResult<CashDiscrepancyReportDto>> GetCashDiscrepancyReport(
        [FromQuery] Guid companyId,
        [FromQuery] Guid? branchId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (companyId == Guid.Empty)
            return BadRequest(new { message = "CompanyId query parameter is required." });

        var report = await _service.GetCashDiscrepancyReportAsync(companyId, branchId, fromDate, toDate, cancellationToken);
        return Ok(report);
    }
}
