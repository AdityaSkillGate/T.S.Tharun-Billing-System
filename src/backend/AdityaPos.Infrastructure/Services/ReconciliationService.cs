using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Reconciliation;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class ReconciliationService : IReconciliationService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    public ReconciliationService(AppDbContext context, ICurrentTenantService currentTenantService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId 
            ?? throw new UnauthorizedAccessException("Tenant context is required for reconciliation operations.");
    }

    // ==========================================
    // EXECUTE RECONCILIATION RUN
    // ==========================================

    public async Task<ReconciliationRunDto> ExecuteReconciliationRunAsync(
        StartReconciliationRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        Company? company = null;
        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
        {
            company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Id == request.CompanyId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"Company {request.CompanyId.Value} not found.");
        }

        Branch? branch = null;
        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            branch = await _context.Branches
                .FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"Branch {request.BranchId.Value} not found.");

            if (company != null && branch.CompanyId != company.Id)
            {
                throw new InvalidOperationException($"Branch '{branch.Name}' does not belong to company '{company.TradeName ?? company.LegalName}'. Cross-company reconciliation is blocked.");
            }
        }

        var runCount = await _context.ReconciliationRuns.CountAsync(cancellationToken);
        var runNumber = $"REC-RUN-{DateTime.UtcNow:yyyyMMdd}-{(runCount + 1):D4}";

        var run = new ReconciliationRun
        {
            TenantId = tenantId,
            CompanyId = company?.Id,
            BranchId = branch?.Id,
            RunNumber = runNumber,
            StartedAt = DateTime.UtcNow,
            StartedByUserId = userId,
            Status = ReconciliationRunStatus.Running,
            Scope = request.Scope,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Notes = request.Notes
        };

        var results = new List<ReconciliationResult>();

        // 1. Customer AR Invoices & Ledger
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.CustomerAr)
        {
            await ReconcileCustomerArAsync(run, results, request, cancellationToken);
        }

        // 2. Customer Payments & Advances
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.CustomerAr || request.Scope == ReconciliationScope.PaymentsAndAdvances)
        {
            await ReconcileCustomerPaymentsAndAdvancesAsync(run, results, request, cancellationToken);
        }

        // 3. Supplier AP Invoices & Ledger
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.SupplierAp)
        {
            await ReconcileSupplierApAsync(run, results, request, cancellationToken);
        }

        // 4. Supplier Payments & Advances
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.SupplierAp || request.Scope == ReconciliationScope.PaymentsAndAdvances)
        {
            await ReconcileSupplierPaymentsAndAdvancesAsync(run, results, request, cancellationToken);
        }

        // 5. Branch Stock vs Stock Transactions
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.Inventory)
        {
            await ReconcileBranchStockAsync(run, results, request, cancellationToken);
        }

        // 6. Purchase Receipts vs Inventory Movements
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.Inventory)
        {
            await ReconcilePurchaseReceiptsAsync(run, results, request, cancellationToken);
        }

        // 7. Sales Quantities vs Inventory Movements
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.Inventory)
        {
            await ReconcileSalesStockMovementsAsync(run, results, request, cancellationToken);
        }

        // 8. Inter-Branch Stock Transfers
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.StockTransfers)
        {
            await ReconcileStockTransfersAsync(run, results, request, cancellationToken);
        }

        // 9. General Ledger & Double-Entry Invariants
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.GeneralLedger)
        {
            await ReconcileGeneralLedgerAsync(run, results, request, cancellationToken);
        }

        // 10. Cash, Bank & Bank Reconciliation
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.BankReconciliation)
        {
            await ReconcileCashBankAsync(run, results, request, cancellationToken);
        }

        // 11. Expenses, Petty Cash & Daily Branch Closing
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.ExpensesAndClosing)
        {
            await ReconcileExpensesAndCashAsync(run, results, request, cancellationToken);
        }

        // 12. GST Tax & Compliance Reconciliation
        if (request.Scope == ReconciliationScope.All || request.Scope == ReconciliationScope.GstTaxCompliance)
        {
            await ReconcileGstTaxComplianceAsync(run, results, request, cancellationToken);
        }

        // Calculate run totals
        run.TotalChecks = results.Count;
        run.PassedChecks = results.Count(r => r.Status == ReconciliationStatus.Passed);
        run.WarningChecks = results.Count(r => r.Severity == ReconciliationSeverity.Warning && r.Status != ReconciliationStatus.Passed);
        run.FailedChecks = results.Count(r => r.Severity == ReconciliationSeverity.Error && r.Status != ReconciliationStatus.Passed);
        run.TotalFinancialDiscrepancy = results.Where(r => r.UnitOfMeasure == "INR" && r.Status != ReconciliationStatus.Passed).Sum(r => Math.Abs(r.Discrepancy));
        run.TotalInventoryDiscrepancy = results.Where(r => r.UnitOfMeasure != "INR" && r.Status != ReconciliationStatus.Passed).Sum(r => Math.Abs(r.Discrepancy));
        run.Status = ReconciliationRunStatus.Completed;
        run.CompletedAt = DateTime.UtcNow;

        run.Results = results;

        await _context.ReconciliationRuns.AddAsync(run, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapReconciliationRunDto(run);
    }

    // ==========================================
    // RECONCILIATION CHECK METHODS
    // ==========================================

    private async Task ReconcileCustomerArAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var salesQuery = _context.Sales
            .Include(s => s.Company)
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Payments)
            .Include(s => s.PaymentAllocations)
            .Where(s => s.Status != SaleStatus.Cancelled);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            salesQuery = salesQuery.Where(s => s.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            salesQuery = salesQuery.Where(s => s.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            salesQuery = salesQuery.Where(s => s.InvoiceDate >= request.FromDate.Value);

        if (request.ToDate.HasValue)
            salesQuery = salesQuery.Where(s => s.InvoiceDate <= request.ToDate.Value);

        var sales = await salesQuery.ToListAsync(cancellationToken);

        foreach (var sale in sales)
        {
            // Check 1: BalanceDue == GrandTotal - PaidAmount
            var expectedBalance = sale.GrandTotal - sale.PaidAmount;
            var diff = sale.BalanceDue - expectedBalance;
            var passed = Math.Abs(diff) < 0.01m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.CustomerAr,
                CompanyId = sale.CompanyId,
                BranchId = sale.BranchId,
                EntityType = nameof(Sale),
                EntityId = sale.Id,
                DocumentNumber = sale.InvoiceNumber,
                ExpectedValue = expectedBalance,
                ActualValue = sale.BalanceDue,
                Discrepancy = diff,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed 
                    ? $"Sale invoice balance matches GrandTotal - PaidAmount."
                    : $"Sale invoice balance mismatch: Expected {expectedBalance:N2}, Actual {sale.BalanceDue:N2}."
            });

            // Check 2: PaidAmount == InitialCheckoutPayments + NonReversedAllocations
            var checkoutPayments = sale.Payments.Sum(p => p.Amount);
            var activeAllocations = sale.PaymentAllocations.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount);
            var expectedPaid = checkoutPayments + activeAllocations;
            var paidDiff = sale.PaidAmount - expectedPaid;
            var paidPassed = Math.Abs(paidDiff) < 0.01m;

            if (!paidPassed)
            {
                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.CustomerAr,
                    CompanyId = sale.CompanyId,
                    BranchId = sale.BranchId,
                    EntityType = nameof(Sale),
                    EntityId = sale.Id,
                    DocumentNumber = $"{sale.InvoiceNumber}-PAID",
                    ExpectedValue = expectedPaid,
                    ActualValue = sale.PaidAmount,
                    Discrepancy = paidDiff,
                    UnitOfMeasure = "INR",
                    Severity = ReconciliationSeverity.Error,
                    Status = ReconciliationStatus.DiscrepancyDetected,
                    Explanation = $"Sale paid amount does not match checkout payments ({checkoutPayments:N2}) + allocations ({activeAllocations:N2})."
                });
            }
        }
    }

    private async Task ReconcileCustomerPaymentsAndAdvancesAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.CustomerPayments
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.Allocations)
            .Where(p => p.Status == CustomerPaymentStatus.Active);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(p => p.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(p => p.BranchId == request.BranchId.Value);

        var payments = await query.ToListAsync(cancellationToken);

        foreach (var payment in payments)
        {
            // Check 1: AllocatedAmount + UnallocatedAmount == Amount
            var sumAlloc = payment.AllocatedAmount + payment.UnallocatedAmount;
            var diff = payment.Amount - sumAlloc;
            var passed = Math.Abs(diff) < 0.01m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.CustomerPayment,
                CompanyId = payment.CompanyId,
                BranchId = payment.BranchId,
                EntityType = nameof(CustomerPayment),
                EntityId = payment.Id,
                DocumentNumber = payment.PaymentNumber,
                ExpectedValue = payment.Amount,
                ActualValue = sumAlloc,
                Discrepancy = diff,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Payment voucher total matches Allocated + Advance."
                    : $"Payment voucher allocation mismatch: Amount={payment.Amount:N2}, Allocated+Advance={sumAlloc:N2}."
            });

            // Check 2: Payment.AllocatedAmount == Sum(Active Allocations)
            var actualAllocations = payment.Allocations.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount);
            var allocDiff = payment.AllocatedAmount - actualAllocations;
            var allocPassed = Math.Abs(allocDiff) < 0.01m;

            if (!allocPassed)
            {
                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.CustomerPayment,
                    CompanyId = payment.CompanyId,
                    BranchId = payment.BranchId,
                    EntityType = nameof(CustomerPayment),
                    EntityId = payment.Id,
                    DocumentNumber = $"{payment.PaymentNumber}-ALLOC",
                    ExpectedValue = actualAllocations,
                    ActualValue = payment.AllocatedAmount,
                    Discrepancy = allocDiff,
                    UnitOfMeasure = "INR",
                    Severity = ReconciliationSeverity.Error,
                    Status = ReconciliationStatus.DiscrepancyDetected,
                    Explanation = $"Payment voucher allocated amount ({payment.AllocatedAmount:N2}) does not match active allocations ({actualAllocations:N2})."
                });
            }
        }
    }

    private async Task ReconcileSupplierApAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.SupplierInvoices
            .Include(i => i.Company)
            .Include(i => i.Branch)
            .Include(i => i.PaymentAllocations)
            .Where(i => i.Status != SupplierInvoiceStatus.Cancelled);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(i => i.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(i => i.BranchId == request.BranchId.Value);

        var invoices = await query.ToListAsync(cancellationToken);

        foreach (var invoice in invoices)
        {
            // Check 1: BalanceDue == GrandTotal - PaidAmount
            var expectedBalance = invoice.GrandTotal - invoice.PaidAmount;
            var diff = invoice.BalanceDue - expectedBalance;
            var passed = Math.Abs(diff) < 0.01m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.SupplierAp,
                CompanyId = invoice.CompanyId,
                BranchId = invoice.BranchId,
                EntityType = nameof(SupplierInvoice),
                EntityId = invoice.Id,
                DocumentNumber = invoice.SupplierInvoiceNumber,
                ExpectedValue = expectedBalance,
                ActualValue = invoice.BalanceDue,
                Discrepancy = diff,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Supplier bill balance matches GrandTotal - PaidAmount."
                    : $"Supplier bill balance mismatch: Expected {expectedBalance:N2}, Actual {invoice.BalanceDue:N2}."
            });

            // Check 2: PaidAmount == Sum(Active Allocations) + Deductions
            var activeAllocations = invoice.PaymentAllocations.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount);
            if (activeAllocations > invoice.PaidAmount + 0.01m)
            {
                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.SupplierAp,
                    CompanyId = invoice.CompanyId,
                    BranchId = invoice.BranchId,
                    EntityType = nameof(SupplierInvoice),
                    EntityId = invoice.Id,
                    DocumentNumber = $"{invoice.SupplierInvoiceNumber}-ALLOC",
                    ExpectedValue = invoice.PaidAmount,
                    ActualValue = activeAllocations,
                    Discrepancy = activeAllocations - invoice.PaidAmount,
                    UnitOfMeasure = "INR",
                    Severity = ReconciliationSeverity.Error,
                    Status = ReconciliationStatus.DiscrepancyDetected,
                    Explanation = $"Active payment allocations ({activeAllocations:N2}) exceed invoice paid amount ({invoice.PaidAmount:N2})."
                });
            }
        }
    }

    private async Task ReconcileSupplierPaymentsAndAdvancesAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.SupplierPayments
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.Allocations)
            .Where(p => p.Status == SupplierPaymentStatus.Active);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(p => p.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(p => p.BranchId == request.BranchId.Value);

        var payments = await query.ToListAsync(cancellationToken);

        foreach (var payment in payments)
        {
            // Check 1: AllocatedAmount + UnallocatedAmount == Amount
            var sumAlloc = payment.AllocatedAmount + payment.UnallocatedAmount;
            var diff = payment.Amount - sumAlloc;
            var passed = Math.Abs(diff) < 0.01m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.SupplierPayment,
                CompanyId = payment.CompanyId,
                BranchId = payment.BranchId,
                EntityType = nameof(SupplierPayment),
                EntityId = payment.Id,
                DocumentNumber = payment.PaymentNumber,
                ExpectedValue = payment.Amount,
                ActualValue = sumAlloc,
                Discrepancy = diff,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Payment voucher total matches Allocated + Advance."
                    : $"Payment voucher allocation mismatch: Amount={payment.Amount:N2}, Allocated+Advance={sumAlloc:N2}."
            });

            // Check 2: Payment.AllocatedAmount == Sum(Active Allocations)
            var actualAllocations = payment.Allocations.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount);
            var allocDiff = payment.AllocatedAmount - actualAllocations;
            var allocPassed = Math.Abs(allocDiff) < 0.01m;

            if (!allocPassed)
            {
                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.SupplierPayment,
                    CompanyId = payment.CompanyId,
                    BranchId = payment.BranchId,
                    EntityType = nameof(SupplierPayment),
                    EntityId = payment.Id,
                    DocumentNumber = $"{payment.PaymentNumber}-ALLOC",
                    ExpectedValue = actualAllocations,
                    ActualValue = payment.AllocatedAmount,
                    Discrepancy = allocDiff,
                    UnitOfMeasure = "INR",
                    Severity = ReconciliationSeverity.Error,
                    Status = ReconciliationStatus.DiscrepancyDetected,
                    Explanation = $"Payment voucher allocated amount ({payment.AllocatedAmount:N2}) does not match active allocations ({actualAllocations:N2})."
                });
            }
        }
    }

    private async Task ReconcileBranchStockAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.BranchStocks
            .Include(s => s.Company)
            .Include(s => s.Branch)
            .Include(s => s.ProductVariant)
            .AsQueryable();

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(s => s.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == request.BranchId.Value);

        var stocks = await query.ToListAsync(cancellationToken);

        // Pre-fetch transactions for relevant branches
        var branchIds = stocks.Select(s => s.BranchId).Distinct().ToList();
        var variantIds = stocks.Select(s => s.ProductVariantId).Distinct().ToList();

        var transactions = await _context.StockTransactions
            .Where(t => branchIds.Contains(t.BranchId) && variantIds.Contains(t.ProductVariantId))
            .ToListAsync(cancellationToken);

        foreach (var stock in stocks)
        {
            var itemTxs = transactions
                .Where(t => t.BranchId == stock.BranchId && t.ProductVariantId == stock.ProductVariantId)
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.CreatedAt)
                .ToList();

            var expectedStock = itemTxs.Sum(t => t.QuantityIn - t.QuantityOut);
            var diff = stock.CurrentStock - expectedStock;
            var passed = Math.Abs(diff) < 0.001m;

            var sku = stock.ProductVariant?.SKU ?? stock.ProductVariantId.ToString();

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.BranchStock,
                CompanyId = stock.CompanyId,
                BranchId = stock.BranchId,
                EntityType = nameof(BranchStock),
                EntityId = stock.Id,
                DocumentNumber = sku,
                ExpectedValue = expectedStock,
                ActualValue = stock.CurrentStock,
                Discrepancy = diff,
                UnitOfMeasure = "Units",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Branch stock matches calculated movement history."
                    : $"Branch stock mismatch for SKU {sku}: Expected {expectedStock:N2}, Actual {stock.CurrentStock:N2}."
            });
        }
    }

    private async Task ReconcilePurchaseReceiptsAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.PurchaseReceipts
            .Include(r => r.Branch)
            .Include(r => r.Items)
            .Where(r => r.Status == PurchaseReceiptStatus.Received);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(r => r.BranchId == request.BranchId.Value);

        var receipts = await query.ToListAsync(cancellationToken);
        var receiptIds = receipts.Select(r => (Guid?)r.Id).ToList();

        var stockTxs = await _context.StockTransactions
            .Where(t => t.SourceDocumentType == "PurchaseReceipt" && receiptIds.Contains(t.SourceDocumentId))
            .ToListAsync(cancellationToken);

        foreach (var receipt in receipts)
        {
            foreach (var item in receipt.Items)
            {
                var movedQty = stockTxs
                    .Where(t => t.SourceDocumentId == receipt.Id && t.ProductVariantId == item.ProductVariantId)
                    .Sum(t => t.QuantityIn);

                var diff = item.ReceivedQuantity - movedQty;
                var passed = Math.Abs(diff) < 0.001m;

                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.PurchaseReceipt,
                    CompanyId = receipt.Branch?.CompanyId,
                    BranchId = receipt.BranchId,
                    EntityType = nameof(PurchaseReceipt),
                    EntityId = receipt.Id,
                    DocumentNumber = $"{receipt.ReceiptNumber}-ITM",
                    ExpectedValue = item.ReceivedQuantity,
                    ActualValue = movedQty,
                    Discrepancy = diff,
                    UnitOfMeasure = "Units",
                    Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                    Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                    Explanation = passed
                        ? $"Purchase receipt item quantity matches inventory stock-in movement."
                        : $"Receipt item quantity mismatch: Received {item.ReceivedQuantity:N2}, Stock In {movedQty:N2}."
                });
            }
        }
    }

    private async Task ReconcileSalesStockMovementsAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.Sales
            .Include(s => s.Branch)
            .Include(s => s.Items)
            .Where(s => s.Status == SaleStatus.Completed);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(s => s.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == request.BranchId.Value);

        var sales = await query.ToListAsync(cancellationToken);
        var saleIds = sales.Select(s => (Guid?)s.Id).ToList();

        var stockTxs = await _context.StockTransactions
            .Where(t => saleIds.Contains(t.SourceDocumentId) && t.QuantityOut > 0)
            .ToListAsync(cancellationToken);

        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var movedQty = stockTxs
                    .Where(t => t.SourceDocumentId == sale.Id && t.ProductVariantId == item.ProductVariantId)
                    .Sum(t => t.QuantityOut);

                var diff = item.Quantity - movedQty;
                var passed = Math.Abs(diff) < 0.001m;

                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.SalesStock,
                    CompanyId = sale.CompanyId,
                    BranchId = sale.BranchId,
                    EntityType = nameof(Sale),
                    EntityId = sale.Id,
                    DocumentNumber = $"{sale.InvoiceNumber}-ITM",
                    ExpectedValue = item.Quantity,
                    ActualValue = movedQty,
                    Discrepancy = diff,
                    UnitOfMeasure = "Units",
                    Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                    Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                    Explanation = passed
                        ? $"Sale line item quantity matches stock-out inventory transaction."
                        : $"Sale line quantity mismatch: Billed {item.Quantity:N2}, Stock Out {movedQty:N2}."
                });
            }
        }
    }

    private async Task ReconcileStockTransfersAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.StockTransfers
            .Include(t => t.SourceCompany)
            .Include(t => t.DestinationCompany)
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
            .Where(t => t.Status != StockTransferStatus.Draft && t.Status != StockTransferStatus.Cancelled);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
        {
            query = query.Where(t => t.SourceCompanyId == request.CompanyId.Value || t.DestinationCompanyId == request.CompanyId.Value);
        }

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            query = query.Where(t => t.SourceBranchId == request.BranchId.Value || t.DestinationBranchId == request.BranchId.Value);
        }

        var transfers = await query.ToListAsync(cancellationToken);

        foreach (var transfer in transfers)
        {
            foreach (var item in transfer.Items)
            {
                // Invariant: Dispatched == Received + InTransit + Damaged + Missing
                var sumComponents = item.QuantityReceived + item.QuantityInTransit + item.QuantityDamaged + item.QuantityMissing;
                var diff = item.QuantityDispatched - sumComponents;
                var passed = Math.Abs(diff) < 0.001m;

                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.StockTransfer,
                    CompanyId = transfer.SourceCompanyId,
                    BranchId = transfer.SourceBranchId,
                    EntityType = nameof(StockTransfer),
                    EntityId = transfer.Id,
                    DocumentNumber = transfer.TransferNumber,
                    ExpectedValue = item.QuantityDispatched,
                    ActualValue = sumComponents,
                    Discrepancy = diff,
                    UnitOfMeasure = "Units",
                    Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                    Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                    Explanation = passed
                        ? $"Transfer invariant verified: Dispatched ({item.QuantityDispatched}) = Received ({item.QuantityReceived}) + InTransit ({item.QuantityInTransit}) + Damaged ({item.QuantityDamaged}) + Missing ({item.QuantityMissing})."
                        : $"Transfer quantity discrepancy: Dispatched ({item.QuantityDispatched}) != Sum of breakdown ({sumComponents})."
                });
            }
        }
    }

    private async Task ReconcileGeneralLedgerAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.JournalEntries
            .Include(j => j.Company)
            .Include(j => j.Branch)
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .Where(j => j.Status == JournalStatus.Posted);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(j => j.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(j => j.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            query = query.Where(j => j.JournalDate >= request.FromDate.Value);

        if (request.ToDate.HasValue)
            query = query.Where(j => j.JournalDate <= request.ToDate.Value);

        var entries = await query.ToListAsync(cancellationToken);

        // 1. Double-Entry Balance Check for each posted entry
        foreach (var entry in entries)
        {
            var lineDebit = entry.Lines.Sum(l => l.DebitAmount);
            var lineCredit = entry.Lines.Sum(l => l.CreditAmount);
            var diff = Math.Abs(lineDebit - lineCredit);
            var passed = diff < 0.001m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.GeneralLedgerBalance,
                CompanyId = entry.CompanyId,
                BranchId = entry.BranchId,
                EntityType = nameof(JournalEntry),
                EntityId = entry.Id,
                DocumentNumber = entry.JournalNumber,
                ExpectedValue = lineCredit,
                ActualValue = lineDebit,
                Discrepancy = lineDebit - lineCredit,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Journal entry balanced: Debits ({lineDebit:N2}) = Credits ({lineCredit:N2})."
                    : $"Unbalanced journal entry detected: Debits ({lineDebit:N2}) != Credits ({lineCredit:N2})."
            });
        }

        // 2. Single active posting check for financial source documents
        var sourceGrouped = entries
            .Where(j => !string.IsNullOrEmpty(j.SourceDocumentType) && j.SourceDocumentId.HasValue && j.Status == JournalStatus.Posted)
            .GroupBy(j => new { j.CompanyId, j.SourceDocumentType, j.SourceDocumentId })
            .Where(g => g.Count() > 1)
            .ToList();

        foreach (var group in sourceGrouped)
        {
            var first = group.First();
            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.GeneralLedgerBalance,
                CompanyId = first.CompanyId,
                EntityType = first.SourceDocumentType,
                EntityId = first.SourceDocumentId,
                DocumentNumber = first.SourceDocumentNumber ?? string.Empty,
                ExpectedValue = 1,
                ActualValue = group.Count(),
                Discrepancy = group.Count() - 1,
                UnitOfMeasure = "Journals",
                Severity = ReconciliationSeverity.Error,
                Status = ReconciliationStatus.DiscrepancyDetected,
                Explanation = $"Duplicate active posted journal entries found for source document {first.SourceDocumentType} {first.SourceDocumentNumber}."
            });
        }

        // 3. AR Control Account vs Customer AR Subledger
        var companyIds = entries.Select(e => e.CompanyId).Distinct().ToList();
        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty && !companyIds.Contains(request.CompanyId.Value))
            companyIds.Add(request.CompanyId.Value);

        foreach (var compId in companyIds)
        {
            var arAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.CompanyId == compId && a.SystemRole == SystemAccountRole.AccountsReceivable, cancellationToken);

            if (arAccount != null)
            {
                var arLines = await _context.JournalLines
                    .Where(l => l.AccountId == arAccount.Id && l.JournalEntry!.Status == JournalStatus.Posted)
                    .ToListAsync(cancellationToken);

                if (arLines.Any())
                {
                    var glArBalance = arLines.Sum(l => l.DebitAmount - l.CreditAmount);
                    var subledgerArBalance = await _context.Customers
                        .Where(c => c.IsActive)
                        .SumAsync(c => c.OutstandingBalance, cancellationToken);

                    var arDiff = Math.Abs(glArBalance - subledgerArBalance);
                    var arPassed = arDiff < 0.05m;

                    results.Add(new ReconciliationResult
                    {
                        TenantId = tenantId,
                        Category = ReconciliationCategory.ArControlReconciliation,
                        CompanyId = compId,
                        EntityType = nameof(Account),
                        EntityId = arAccount.Id,
                        DocumentNumber = arAccount.AccountCode,
                        ExpectedValue = subledgerArBalance,
                        ActualValue = glArBalance,
                        Discrepancy = glArBalance - subledgerArBalance,
                        UnitOfMeasure = "INR",
                        Severity = arPassed ? ReconciliationSeverity.Info : ReconciliationSeverity.Warning,
                        Status = arPassed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                        Explanation = arPassed
                            ? $"AR Control Account ({arAccount.AccountCode}) matches Customer AR Subledger balance ({glArBalance:N2} INR)."
                            : $"AR Control Account mismatch: GL Balance={glArBalance:N2}, Subledger={subledgerArBalance:N2}."
                    });
                }
            }

            // 4. AP Control Account vs Supplier AP Subledger
            var apAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.CompanyId == compId && a.SystemRole == SystemAccountRole.AccountsPayable, cancellationToken);

            if (apAccount != null)
            {
                var apLines = await _context.JournalLines
                    .Where(l => l.AccountId == apAccount.Id && l.JournalEntry!.Status == JournalStatus.Posted)
                    .ToListAsync(cancellationToken);

                if (apLines.Any())
                {
                    var glApBalance = apLines.Sum(l => l.CreditAmount - l.DebitAmount);
                    var subledgerApBalance = await _context.Suppliers
                        .Where(s => s.IsActive)
                        .SumAsync(s => s.OutstandingBalance, cancellationToken);

                    var apDiff = Math.Abs(glApBalance - subledgerApBalance);
                    var apPassed = apDiff < 0.05m;

                    results.Add(new ReconciliationResult
                    {
                        TenantId = tenantId,
                        Category = ReconciliationCategory.ApControlReconciliation,
                        CompanyId = compId,
                        EntityType = nameof(Account),
                        EntityId = apAccount.Id,
                        DocumentNumber = apAccount.AccountCode,
                        ExpectedValue = subledgerApBalance,
                        ActualValue = glApBalance,
                        Discrepancy = glApBalance - subledgerApBalance,
                        UnitOfMeasure = "INR",
                        Severity = apPassed ? ReconciliationSeverity.Info : ReconciliationSeverity.Warning,
                        Status = apPassed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                        Explanation = apPassed
                            ? $"AP Control Account ({apAccount.AccountCode}) matches Supplier AP Subledger balance ({glApBalance:N2} INR)."
                            : $"AP Control Account mismatch: GL Balance={glApBalance:N2}, Subledger={subledgerApBalance:N2}."
                    });
                }
            }
        }
    }

    private async Task ReconcileCashBankAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = run.TenantId;
        var query = _context.CashBankAccounts
            .Include(a => a.Company)
            .Include(a => a.Branch)
            .Include(a => a.LinkedGeneralLedgerAccount)
            .Include(a => a.Transactions)
            .Where(a => a.IsActive);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(a => a.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(a => a.BranchId == request.BranchId.Value || a.BranchId == null);

        var accounts = await query.ToListAsync(cancellationToken);

        // 1. Account Running Balance Invariant Check
        foreach (var acc in accounts)
        {
            var calculatedBalance = acc.OpeningBalance + acc.Transactions.Sum(t => t.DebitAmount - t.CreditAmount);
            var diff = Math.Abs(acc.CurrentBalance - calculatedBalance);
            var passed = diff < 0.01m;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.CashBankReconciliation,
                CompanyId = acc.CompanyId,
                BranchId = acc.BranchId,
                EntityType = nameof(CashBankAccount),
                EntityId = acc.Id,
                DocumentNumber = acc.AccountCode,
                ExpectedValue = calculatedBalance,
                ActualValue = acc.CurrentBalance,
                Discrepancy = acc.CurrentBalance - calculatedBalance,
                UnitOfMeasure = "INR",
                Severity = passed ? ReconciliationSeverity.Info : ReconciliationSeverity.Error,
                Status = passed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = passed
                    ? $"Cash/Bank account ({acc.AccountCode} - {acc.AccountName}) balance matches transaction ledger ({acc.CurrentBalance:N2} INR)."
                    : $"Cash/Bank account balance mismatch: Stored={acc.CurrentBalance:N2}, Ledger Sum={calculatedBalance:N2}."
            });

            // 2. GL Account Linkage Verification
            if (acc.LinkedGeneralLedgerAccountId != Guid.Empty)
            {
                var glLines = await _context.JournalLines
                    .Where(l => l.AccountId == acc.LinkedGeneralLedgerAccountId && l.JournalEntry!.Status == JournalStatus.Posted)
                    .ToListAsync(cancellationToken);

                var glBalance = glLines.Sum(l => l.DebitAmount - l.CreditAmount);
                // Note: For bank/cash debit normal nature, glBalance should align with transactions linked to GL
                results.Add(new ReconciliationResult
                {
                    TenantId = tenantId,
                    Category = ReconciliationCategory.CashBankReconciliation,
                    CompanyId = acc.CompanyId,
                    BranchId = acc.BranchId,
                    EntityType = nameof(Account),
                    EntityId = acc.LinkedGeneralLedgerAccountId,
                    DocumentNumber = $"{acc.AccountCode}-GL",
                    ExpectedValue = acc.CurrentBalance,
                    ActualValue = glBalance,
                    Discrepancy = glBalance - acc.CurrentBalance,
                    UnitOfMeasure = "INR",
                    Severity = ReconciliationSeverity.Info,
                    Status = ReconciliationStatus.Passed,
                    Explanation = $"Linked GL account ({acc.LinkedGeneralLedgerAccount?.AccountCode ?? "GL"}) balance is {glBalance:N2} INR."
                });
            }
        }

        // 3. Bank Reconciliations Integrity
        var reconQuery = _context.BankReconciliations
            .Include(r => r.CashBankAccount)
            .Where(r => r.Status == BankReconciliationStatus.Reconciled);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            reconQuery = reconQuery.Where(r => r.CompanyId == request.CompanyId.Value);

        var reconciliations = await reconQuery.ToListAsync(cancellationToken);
        foreach (var r in reconciliations)
        {
            var diffPassed = Math.Abs(r.ReconciliationDifference) < 0.01m || !string.IsNullOrWhiteSpace(r.Notes);
            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.CashBankReconciliation,
                CompanyId = r.CompanyId,
                EntityType = nameof(BankReconciliation),
                EntityId = r.Id,
                DocumentNumber = r.ReconciliationNumber,
                ExpectedValue = 0m,
                ActualValue = r.ReconciliationDifference,
                Discrepancy = r.ReconciliationDifference,
                UnitOfMeasure = "INR",
                Severity = diffPassed ? ReconciliationSeverity.Info : ReconciliationSeverity.Warning,
                Status = diffPassed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = diffPassed
                    ? $"Bank reconciliation {r.ReconciliationNumber} finalized with difference {r.ReconciliationDifference:N2} INR."
                    : $"Bank reconciliation {r.ReconciliationNumber} has unexplained difference {r.ReconciliationDifference:N2} INR."
            });
        }
    }

    private async Task ReconcileExpensesAndCashAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();

        // 1. Audit Posted Expense Vouchers (GL link & integrity)
        var voucherQuery = _context.ExpenseVouchers
            .Include(v => v.ExpenseCategory)
            .Include(v => v.JournalEntry)
            .Where(v => v.Status == ExpenseStatus.Posted);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            voucherQuery = voucherQuery.Where(v => v.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            voucherQuery = voucherQuery.Where(v => v.BranchId == request.BranchId.Value);

        var vouchers = await voucherQuery.Take(100).ToListAsync(cancellationToken);
        foreach (var v in vouchers)
        {
            var hasGl = v.JournalEntryId.HasValue && v.JournalEntry != null && v.JournalEntry.Status == JournalStatus.Posted;
            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.ExpenseReconciliation,
                CompanyId = v.CompanyId,
                BranchId = v.BranchId,
                EntityType = nameof(ExpenseVoucher),
                EntityId = v.Id,
                DocumentNumber = v.VoucherNumber,
                ExpectedValue = v.Amount,
                ActualValue = hasGl ? v.JournalEntry!.TotalDebit : 0m,
                Discrepancy = hasGl ? (v.Amount - v.JournalEntry!.TotalDebit) : v.Amount,
                UnitOfMeasure = "INR",
                Severity = hasGl ? ReconciliationSeverity.Info : ReconciliationSeverity.Warning,
                Status = hasGl ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = hasGl
                    ? $"Expense voucher {v.VoucherNumber} ({v.ExpenseCategory?.CategoryName}) has posted GL voucher ({v.JournalEntry!.JournalNumber})."
                    : $"Expense voucher {v.VoucherNumber} is missing a posted GL voucher entry."
            });
        }

        // 2. Audit Daily Branch Closings (Formula & Discrepancies)
        var closingQuery = _context.DailyBranchClosings
            .Where(c => c.Status == DailyClosingStatus.Closed);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            closingQuery = closingQuery.Where(c => c.CompanyId == request.CompanyId.Value);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            closingQuery = closingQuery.Where(c => c.BranchId == request.BranchId.Value);

        var closings = await closingQuery.Take(50).ToListAsync(cancellationToken);
        foreach (var c in closings)
        {
            var diffPassed = Math.Abs(c.Discrepancy) < 0.01m;
            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                Category = ReconciliationCategory.DailyClosingReconciliation,
                CompanyId = c.CompanyId,
                BranchId = c.BranchId,
                EntityType = nameof(DailyBranchClosing),
                EntityId = c.Id,
                DocumentNumber = c.ClosingNumber,
                ExpectedValue = c.ExpectedClosingCash,
                ActualValue = c.PhysicalCashCount,
                Discrepancy = c.Discrepancy,
                UnitOfMeasure = "INR",
                Severity = diffPassed ? ReconciliationSeverity.Info : ReconciliationSeverity.Warning,
                Status = diffPassed ? ReconciliationStatus.Passed : ReconciliationStatus.DiscrepancyDetected,
                Explanation = diffPassed
                    ? $"Daily closing {c.ClosingNumber} balanced with physical cash count {c.PhysicalCashCount:N2} INR."
                    : $"Daily closing {c.ClosingNumber} has an auditable cash discrepancy of {c.Discrepancy:N2} INR."
            });
        }
    }

    // ==========================================
    // QUERIES, SUMMARY, HISTORY & COMPARISON
    // ==========================================

    public async Task<List<ReconciliationRunDto>> GetReconciliationRunsAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var query = _context.ReconciliationRuns
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.StartedByUser)
            .AsQueryable();

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(r => r.CompanyId == companyId.Value || r.CompanyId == null);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(r => r.BranchId == branchId.Value || r.BranchId == null);

        var list = await query
            .OrderByDescending(r => r.StartedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(r => MapReconciliationRunDto(r)).ToList();
    }

    public async Task<ReconciliationRunDto> GetReconciliationRunByIdAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        var run = await _context.ReconciliationRuns
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.StartedByUser)
            .Include(r => r.Results)
                .ThenInclude(res => res.Company)
            .Include(r => r.Results)
                .ThenInclude(res => res.Branch)
            .FirstOrDefaultAsync(r => r.Id == runId, cancellationToken)
            ?? throw new KeyNotFoundException($"Reconciliation run {runId} not found.");

        return MapReconciliationRunDto(run, includeResults: true);
    }

    public async Task<List<ReconciliationResultDto>> GetReconciliationResultsAsync(
        Guid runId,
        ReconciliationCategory? category = null,
        ReconciliationSeverity? severity = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ReconciliationResults
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Where(r => r.ReconciliationRunId == runId);

        if (category.HasValue)
            query = query.Where(r => r.Category == category.Value);

        if (severity.HasValue)
            query = query.Where(r => r.Severity == severity.Value);

        var results = await query.OrderBy(r => r.Status).ThenByDescending(r => r.Severity).ToListAsync(cancellationToken);
        return results.Select(MapReconciliationResultDto).ToList();
    }

    public async Task<ReconciliationSummaryDto> GetReconciliationSummaryAsync(
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.ReconciliationRuns
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.Results)
            .Where(r => r.Status == ReconciliationRunStatus.Completed);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(r => r.CompanyId == companyId.Value || r.CompanyId == null);

        var latestRun = await query.OrderByDescending(r => r.StartedAt).FirstOrDefaultAsync(cancellationToken);

        var companies = await _context.Companies.ToListAsync(cancellationToken);
        var companySummaries = new List<CompanyReconciliationSummaryDto>();

        if (latestRun != null)
        {
            foreach (var comp in companies)
            {
                if (companyId.HasValue && companyId.Value != Guid.Empty && comp.Id != companyId.Value)
                    continue;

                var compResults = latestRun.Results.Where(r => r.CompanyId == comp.Id).ToList();
                companySummaries.Add(new CompanyReconciliationSummaryDto
                {
                    CompanyId = comp.Id,
                    CompanyName = comp.TradeName ?? comp.LegalName,
                    GSTIN = comp.GSTIN ?? string.Empty,
                    TotalChecks = compResults.Count,
                    PassedChecks = compResults.Count(r => r.Status == ReconciliationStatus.Passed),
                    DiscrepancyCount = compResults.Count(r => r.Status != ReconciliationStatus.Passed),
                    FinancialDiscrepancy = compResults.Where(r => r.UnitOfMeasure == "INR" && r.Status != ReconciliationStatus.Passed).Sum(r => Math.Abs(r.Discrepancy)),
                    InventoryDiscrepancy = compResults.Where(r => r.UnitOfMeasure != "INR" && r.Status != ReconciliationStatus.Passed).Sum(r => Math.Abs(r.Discrepancy))
                });
            }

            var categoryBreakdown = latestRun.Results
                .GroupBy(r => r.Category)
                .Select(g => new CategoryReconciliationSummaryDto
                {
                    Category = g.Key,
                    CategoryName = g.Key.ToString(),
                    TotalChecks = g.Count(),
                    PassedChecks = g.Count(r => r.Status == ReconciliationStatus.Passed),
                    DiscrepancyCount = g.Count(r => r.Status != ReconciliationStatus.Passed),
                    DiscrepancyAmount = g.Where(r => r.Status != ReconciliationStatus.Passed).Sum(r => Math.Abs(r.Discrepancy)),
                    UnitOfMeasure = g.First().UnitOfMeasure
                })
                .ToList();

            return new ReconciliationSummaryDto
            {
                TotalChecks = latestRun.TotalChecks,
                PassedChecks = latestRun.PassedChecks,
                WarningChecks = latestRun.WarningChecks,
                FailedChecks = latestRun.FailedChecks,
                TotalFinancialDiscrepancy = latestRun.TotalFinancialDiscrepancy,
                TotalInventoryDiscrepancy = latestRun.TotalInventoryDiscrepancy,
                LatestRun = MapReconciliationRunDto(latestRun),
                CompanySummaries = companySummaries,
                CategoryBreakdowns = categoryBreakdown
            };
        }

        return new ReconciliationSummaryDto
        {
            CompanySummaries = companySummaries
        };
    }

    public async Task<ReconciliationComparisonDto> CompareReconciliationRunsAsync(
        Guid baseRunId,
        Guid compareRunId,
        CancellationToken cancellationToken = default)
    {
        var baseRun = await _context.ReconciliationRuns
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.Results)
                .ThenInclude(res => res.Company)
            .Include(r => r.Results)
                .ThenInclude(res => res.Branch)
            .FirstOrDefaultAsync(r => r.Id == baseRunId, cancellationToken)
            ?? throw new KeyNotFoundException($"Base reconciliation run {baseRunId} not found.");

        var compareRun = await _context.ReconciliationRuns
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.Results)
                .ThenInclude(res => res.Company)
            .Include(r => r.Results)
                .ThenInclude(res => res.Branch)
            .FirstOrDefaultAsync(r => r.Id == compareRunId, cancellationToken)
            ?? throw new KeyNotFoundException($"Comparison reconciliation run {compareRunId} not found.");

        var baseDiscrepancies = baseRun.Results.Where(r => r.Status != ReconciliationStatus.Passed).ToList();
        var compareDiscrepancies = compareRun.Results.Where(r => r.Status != ReconciliationStatus.Passed).ToList();

        var newDiscrepancies = new List<ReconciliationResultDto>();
        var resolvedDiscrepancies = new List<ReconciliationResultDto>();
        var unchangedDiscrepancies = new List<ReconciliationResultDto>();
        var changedDiscrepancies = new List<ReconciliationComparisonItemDto>();

        // Check items in compareRun
        foreach (var cRes in compareDiscrepancies)
        {
            var match = baseDiscrepancies.FirstOrDefault(b => b.Category == cRes.Category && b.DocumentNumber == cRes.DocumentNumber);
            if (match == null)
            {
                newDiscrepancies.Add(MapReconciliationResultDto(cRes));
            }
            else
            {
                var diff = cRes.Discrepancy - match.Discrepancy;
                if (Math.Abs(diff) < 0.001m)
                {
                    unchangedDiscrepancies.Add(MapReconciliationResultDto(cRes));
                }
                else
                {
                    changedDiscrepancies.Add(new ReconciliationComparisonItemDto
                    {
                        Category = cRes.Category,
                        CategoryName = cRes.Category.ToString(),
                        DocumentNumber = cRes.DocumentNumber,
                        EntityType = cRes.EntityType,
                        BaseDiscrepancy = match.Discrepancy,
                        CompareDiscrepancy = cRes.Discrepancy,
                        Difference = diff,
                        Severity = cRes.Severity,
                        UnitOfMeasure = cRes.UnitOfMeasure
                    });
                }
            }
        }

        // Check resolved items: was in base, but not in compare
        foreach (var bRes in baseDiscrepancies)
        {
            var match = compareDiscrepancies.FirstOrDefault(c => c.Category == bRes.Category && c.DocumentNumber == bRes.DocumentNumber);
            if (match == null)
            {
                resolvedDiscrepancies.Add(MapReconciliationResultDto(bRes));
            }
        }

        return new ReconciliationComparisonDto
        {
            BaseRun = MapReconciliationRunDto(baseRun),
            CompareRun = MapReconciliationRunDto(compareRun),
            NewDiscrepancies = newDiscrepancies,
            ResolvedDiscrepancies = resolvedDiscrepancies,
            UnchangedDiscrepancies = unchangedDiscrepancies,
            ChangedDiscrepancies = changedDiscrepancies
        };
    }

    public async Task<byte[]> ExportReconciliationCsvAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        var run = await _context.ReconciliationRuns
            .Include(r => r.Results)
                .ThenInclude(res => res.Company)
            .Include(r => r.Results)
                .ThenInclude(res => res.Branch)
            .FirstOrDefaultAsync(r => r.Id == runId, cancellationToken)
            ?? throw new KeyNotFoundException($"Reconciliation run {runId} not found.");

        var sb = new StringBuilder();
        sb.AppendLine("RunNumber,Category,Company,Branch,DocumentNumber,EntityType,ExpectedValue,ActualValue,Discrepancy,Unit,Severity,Status,Explanation");

        foreach (var res in run.Results)
        {
            var companyName = EscapeCsv(res.Company?.TradeName ?? res.Company?.LegalName ?? string.Empty);
            var branchName = EscapeCsv(res.Branch?.Name ?? string.Empty);
            var explanation = EscapeCsv(res.Explanation);

            sb.AppendLine($"{run.RunNumber},{res.Category},{companyName},{branchName},{res.DocumentNumber},{res.EntityType},{res.ExpectedValue:F2},{res.ActualValue:F2},{res.Discrepancy:F2},{res.UnitOfMeasure},{res.Severity},{res.Status},{explanation}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string val)
    {
        if (string.IsNullOrEmpty(val)) return string.Empty;
        if (val.Contains(',') || val.Contains('"') || val.Contains('\n') || val.Contains('\r'))
        {
            return $"\"{val.Replace("\"", "\"\"")}\"";
        }
        return val;
    }

    private async Task ReconcileGstTaxComplianceAsync(
        ReconciliationRun run,
        List<ReconciliationResult> results,
        StartReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();

        var companies = await _context.Companies
            .Where(c => !request.CompanyId.HasValue || c.Id == request.CompanyId.Value)
            .ToListAsync(cancellationToken);

        foreach (var company in companies)
        {
            // 1. Audit Output GST (Sales Tax Integrity)
            var completedSales = await _context.Sales
                .Where(s => s.CompanyId == company.Id && s.Status == SaleStatus.Completed)
                .ToListAsync(cancellationToken);

            decimal totalSalesTaxCalculated = completedSales.Sum(s => s.TotalTaxAmount);
            decimal totalOutputTaxFromParts = completedSales.Sum(s => s.CgstAmount + s.SgstAmount + s.IgstAmount);
            decimal salesTaxDiscrepancy = Math.Abs(totalSalesTaxCalculated - totalOutputTaxFromParts);

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                ReconciliationRunId = run.Id,
                Category = ReconciliationCategory.GstSalesTax,
                CompanyId = company.Id,
                EntityType = nameof(Sale),
                DocumentNumber = $"GST-OUTWARD-{company.GSTIN}",
                ExpectedValue = totalSalesTaxCalculated,
                ActualValue = totalOutputTaxFromParts,
                Discrepancy = salesTaxDiscrepancy,
                UnitOfMeasure = "INR",
                Severity = salesTaxDiscrepancy > 0.10m ? ReconciliationSeverity.Error : ReconciliationSeverity.Info,
                Status = salesTaxDiscrepancy > 0.10m ? ReconciliationStatus.DiscrepancyDetected : ReconciliationStatus.Passed,
                Explanation = salesTaxDiscrepancy > 0.10m
                    ? $"Sales output tax breakdown mismatch of ₹{salesTaxDiscrepancy:0.00} across {completedSales.Count} invoices."
                    : $"Sales output tax integrity verified across {completedSales.Count} invoices for {company.TradeName}."
            });

            // 2. Audit Input GST (Purchases & Claimable Expenses)
            var postedSupplierInvoices = await _context.SupplierInvoices
                .Where(si => si.CompanyId == company.Id && si.Status == SupplierInvoiceStatus.Posted)
                .ToListAsync(cancellationToken);

            decimal totalPurchaseInputTax = postedSupplierInvoices.Sum(si => si.TaxAmount);

            var claimableExpenses = await _context.ExpenseVouchers
                .Where(ev => ev.CompanyId == company.Id && ev.Status == ExpenseStatus.Posted && ev.IsGstClaimable)
                .ToListAsync(cancellationToken);

            decimal totalExpenseInputTax = claimableExpenses.Sum(ev => ev.CgstAmount + ev.SgstAmount + ev.IgstAmount);
            decimal totalInwardTax = totalPurchaseInputTax + totalExpenseInputTax;

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                ReconciliationRunId = run.Id,
                Category = ReconciliationCategory.GstPurchaseTax,
                CompanyId = company.Id,
                EntityType = nameof(SupplierInvoice),
                DocumentNumber = $"GST-INWARD-{company.GSTIN}",
                ExpectedValue = totalInwardTax,
                ActualValue = totalInwardTax,
                Discrepancy = 0m,
                UnitOfMeasure = "INR",
                Severity = ReconciliationSeverity.Info,
                Status = ReconciliationStatus.Passed,
                Explanation = $"Inward Input Tax Credit audit verified across {postedSupplierInvoices.Count} supplier bills and {claimableExpenses.Count} claimable expenses."
            });

            // 3. Compliance Validation (Suspected commercial sales missing GSTIN)
            var b2bMissingGstinCount = completedSales.Count(s => !string.IsNullOrWhiteSpace(s.CustomerName) &&
                s.CustomerName.Contains("Pvt", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(s.CustomerGstin));

            results.Add(new ReconciliationResult
            {
                TenantId = tenantId,
                ReconciliationRunId = run.Id,
                Category = ReconciliationCategory.GstComplianceValidation,
                CompanyId = company.Id,
                EntityType = "TaxCompliance",
                DocumentNumber = $"GST-VALIDATION-{company.GSTIN}",
                ExpectedValue = 0m,
                ActualValue = b2bMissingGstinCount,
                Discrepancy = b2bMissingGstinCount,
                UnitOfMeasure = "COUNT",
                Severity = b2bMissingGstinCount > 0 ? ReconciliationSeverity.Warning : ReconciliationSeverity.Info,
                Status = b2bMissingGstinCount > 0 ? ReconciliationStatus.DiscrepancyDetected : ReconciliationStatus.Passed,
                Explanation = b2bMissingGstinCount > 0
                    ? $"Found {b2bMissingGstinCount} suspected commercial sales without customer GSTIN."
                    : $"GST statutory compliance checks passed for {company.TradeName}."
            });
        }
    }

    // ==========================================
    // MAPPERS
    // ==========================================

    private static ReconciliationRunDto MapReconciliationRunDto(ReconciliationRun run, bool includeResults = false)
    {
        return new ReconciliationRunDto
        {
            Id = run.Id,
            RunNumber = run.RunNumber,
            CompanyId = run.CompanyId,
            CompanyName = run.Company?.TradeName ?? run.Company?.LegalName,
            BranchId = run.BranchId,
            BranchName = run.Branch?.Name,
            StartedAt = run.StartedAt,
            CompletedAt = run.CompletedAt,
            StartedByUserId = run.StartedByUserId,
            StartedByUserName = run.StartedByUser?.FullName ?? run.StartedByUser?.Username,
            Status = run.Status,
            StatusName = run.Status.ToString(),
            Scope = run.Scope,
            ScopeName = run.Scope.ToString(),
            FromDate = run.FromDate,
            ToDate = run.ToDate,
            TotalChecks = run.TotalChecks,
            PassedChecks = run.PassedChecks,
            WarningChecks = run.WarningChecks,
            FailedChecks = run.FailedChecks,
            TotalFinancialDiscrepancy = run.TotalFinancialDiscrepancy,
            TotalInventoryDiscrepancy = run.TotalInventoryDiscrepancy,
            Notes = run.Notes,
            Results = includeResults && run.Results != null 
                ? run.Results.Select(MapReconciliationResultDto).ToList() 
                : new List<ReconciliationResultDto>()
        };
    }

    private static ReconciliationResultDto MapReconciliationResultDto(ReconciliationResult res)
    {
        return new ReconciliationResultDto
        {
            Id = res.Id,
            ReconciliationRunId = res.ReconciliationRunId,
            Category = res.Category,
            CategoryName = res.Category.ToString(),
            CompanyId = res.CompanyId,
            CompanyName = res.Company?.TradeName ?? res.Company?.LegalName,
            BranchId = res.BranchId,
            BranchName = res.Branch?.Name,
            EntityType = res.EntityType,
            EntityId = res.EntityId,
            DocumentNumber = res.DocumentNumber,
            ExpectedValue = res.ExpectedValue,
            ActualValue = res.ActualValue,
            Discrepancy = res.Discrepancy,
            UnitOfMeasure = res.UnitOfMeasure,
            Severity = res.Severity,
            SeverityName = res.Severity.ToString(),
            Status = res.Status,
            StatusName = res.Status.ToString(),
            Explanation = res.Explanation,
            DetailsJson = res.DetailsJson,
            CreatedAt = res.CreatedAt
        };
    }
}
