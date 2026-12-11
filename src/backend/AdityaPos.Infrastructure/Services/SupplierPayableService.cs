using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class SupplierPayableService : ISupplierPayableService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    public SupplierPayableService(AppDbContext context, ICurrentTenantService currentTenantService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId 
            ?? throw new UnauthorizedAccessException("Tenant context is required for accounts payable operations.");
    }

    // ==========================================
    // DASHBOARD & SUMMARIES
    // ==========================================

    public async Task<SupplierApDashboardDto> GetApDashboardAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var openInvoices = await _context.SupplierInvoices
            .Where(i => i.Status != SupplierInvoiceStatus.Cancelled && i.BalanceDue > 0)
            .ToListAsync(cancellationToken);

        var activePayments = await _context.SupplierPayments
            .Where(p => p.Status == SupplierPaymentStatus.Active)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalPayable = openInvoices.Sum(i => i.BalanceDue);
        var totalOverdue = openInvoices.Where(i => i.DueDate < now).Sum(i => i.BalanceDue);
        var totalAdvances = activePayments.Sum(p => p.UnallocatedAmount);
        var paymentsThisMonth = activePayments.Where(p => p.PaymentDate >= startOfMonth).Sum(p => p.Amount);

        var overdueSuppliers = openInvoices
            .Where(i => i.DueDate < now)
            .Select(i => i.SupplierId)
            .Distinct()
            .Count();

        var suppliersWithDues = openInvoices
            .Select(i => i.SupplierId)
            .Distinct()
            .Count();

        // Company summaries
        var companies = await _context.Companies.ToListAsync(cancellationToken);
        var tharunPaintsCompany = companies.FirstOrDefault(c =>
            c.TradeName.Contains("Tharun", StringComparison.OrdinalIgnoreCase) ||
            c.LegalName.Contains("Tharun", StringComparison.OrdinalIgnoreCase))
            ?? companies.FirstOrDefault(c => c.GSTIN == "33EXLPS0720R2ZV");
        var uniTechCompany = companies.FirstOrDefault(c =>
            c.TradeName.Contains("UniTech", StringComparison.OrdinalIgnoreCase) ||
            c.LegalName.Contains("UniTech", StringComparison.OrdinalIgnoreCase))
            ?? companies.FirstOrDefault(c => c.GSTIN == "33EXLPS0720R1ZW");

        CompanyPayableSummaryDto? tharunSummary = null;
        if (tharunPaintsCompany != null)
        {
            var tharunInvoices = openInvoices.Where(i => i.CompanyId == tharunPaintsCompany.Id).ToList();
            var tharunPayments = activePayments.Where(p => p.CompanyId == tharunPaintsCompany.Id).ToList();
            tharunSummary = new CompanyPayableSummaryDto
            {
                CompanyId = tharunPaintsCompany.Id,
                CompanyName = tharunPaintsCompany.TradeName ?? tharunPaintsCompany.LegalName,
                GSTIN = tharunPaintsCompany.GSTIN ?? string.Empty,
                TotalPayable = tharunInvoices.Sum(i => i.BalanceDue),
                TotalOverdue = tharunInvoices.Where(i => i.DueDate < now).Sum(i => i.BalanceDue),
                TotalAdvance = tharunPayments.Sum(p => p.UnallocatedAmount),
                OpenInvoiceCount = tharunInvoices.Count,
                OverdueInvoiceCount = tharunInvoices.Count(i => i.DueDate < now)
            };
        }

        CompanyPayableSummaryDto? uniTechSummary = null;
        if (uniTechCompany != null)
        {
            var uniInvoices = openInvoices.Where(i => i.CompanyId == uniTechCompany.Id).ToList();
            var uniPayments = activePayments.Where(p => p.CompanyId == uniTechCompany.Id).ToList();
            uniTechSummary = new CompanyPayableSummaryDto
            {
                CompanyId = uniTechCompany.Id,
                CompanyName = uniTechCompany.TradeName ?? uniTechCompany.LegalName,
                GSTIN = uniTechCompany.GSTIN ?? string.Empty,
                TotalPayable = uniInvoices.Sum(i => i.BalanceDue),
                TotalOverdue = uniInvoices.Where(i => i.DueDate < now).Sum(i => i.BalanceDue),
                TotalAdvance = uniPayments.Sum(p => p.UnallocatedAmount),
                OpenInvoiceCount = uniInvoices.Count,
                OverdueInvoiceCount = uniInvoices.Count(i => i.DueDate < now)
            };
        }

        return new SupplierApDashboardDto
        {
            TotalPayable = totalPayable,
            TotalOverdue = totalOverdue,
            TotalAdvances = totalAdvances,
            PaymentsThisMonth = paymentsThisMonth,
            TotalSuppliersWithDues = suppliersWithDues,
            OverdueSupplierCount = overdueSuppliers,
            TharunPaintsSummary = tharunSummary,
            UniTechSummary = uniTechSummary
        };
    }

    public async Task<List<SupplierPayableSummaryDto>> GetSupplierSummariesAsync(
        string? search,
        Guid? companyId,
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.Suppliers.AsQueryable();

        if (activeOnly)
            query = query.Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(term) ||
                s.Code.ToLower().Contains(term) ||
                (s.GSTIN != null && s.GSTIN.ToLower().Contains(term)) ||
                s.Phone.Contains(term));
        }

        var suppliers = await query.OrderBy(s => s.Name).ToListAsync(cancellationToken);
        var companies = await _context.Companies.ToListAsync(cancellationToken);

        var invoicesQuery = _context.SupplierInvoices
            .Where(i => i.Status != SupplierInvoiceStatus.Cancelled && i.BalanceDue > 0);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            invoicesQuery = invoicesQuery.Where(i => i.CompanyId == companyId.Value);

        var allInvoices = await invoicesQuery.ToListAsync(cancellationToken);

        var paymentsQuery = _context.SupplierPayments
            .Where(p => p.Status == SupplierPaymentStatus.Active && p.UnallocatedAmount > 0);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            paymentsQuery = paymentsQuery.Where(p => p.CompanyId == companyId.Value);

        var allPayments = await paymentsQuery.ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var summaries = new List<SupplierPayableSummaryDto>();

        foreach (var supplier in suppliers)
        {
            var supInvoices = allInvoices.Where(i => i.SupplierId == supplier.Id).ToList();
            var supPayments = allPayments.Where(p => p.SupplierId == supplier.Id).ToList();

            var totalPayable = supInvoices.Sum(i => i.BalanceDue);
            var totalOverdue = supInvoices.Where(i => i.DueDate < now).Sum(i => i.BalanceDue);
            var totalAdvance = supPayments.Sum(p => p.UnallocatedAmount);

            var companySummaries = new List<CompanyPayableSummaryDto>();
            foreach (var company in companies)
            {
                if (companyId.HasValue && companyId.Value != Guid.Empty && company.Id != companyId.Value)
                    continue;

                var compInvoices = supInvoices.Where(i => i.CompanyId == company.Id).ToList();
                var compPayments = supPayments.Where(p => p.CompanyId == company.Id).ToList();

                companySummaries.Add(new CompanyPayableSummaryDto
                {
                    CompanyId = company.Id,
                    CompanyName = company.TradeName ?? company.LegalName,
                    GSTIN = company.GSTIN ?? string.Empty,
                    TotalPayable = compInvoices.Sum(i => i.BalanceDue),
                    TotalOverdue = compInvoices.Where(i => i.DueDate < now).Sum(i => i.BalanceDue),
                    TotalAdvance = compPayments.Sum(p => p.UnallocatedAmount),
                    OpenInvoiceCount = compInvoices.Count,
                    OverdueInvoiceCount = compInvoices.Count(i => i.DueDate < now)
                });
            }

            var status = SupplierPayableStatus.GoodStanding;
            if (totalOverdue > 0)
                status = SupplierPayableStatus.PaymentOverdue;
            else if (supplier.CreditLimit > 0 && totalPayable > supplier.CreditLimit)
                status = SupplierPayableStatus.OverCreditLimit;
            else if (supplier.CreditLimit > 0 && totalPayable > (supplier.CreditLimit * 0.8m))
                status = SupplierPayableStatus.NearCreditLimit;

            summaries.Add(new SupplierPayableSummaryDto
            {
                SupplierId = supplier.Id,
                SupplierCode = supplier.Code,
                SupplierName = supplier.Name,
                GSTIN = supplier.GSTIN,
                Phone = supplier.Phone,
                CreditPeriodDays = supplier.CreditPeriodDays,
                CreditLimit = supplier.CreditLimit,
                TotalPayable = totalPayable,
                TotalOverdue = totalOverdue,
                TotalAdvance = totalAdvance,
                Status = status,
                StatusName = status switch
                {
                    SupplierPayableStatus.GoodStanding => "Good Standing",
                    SupplierPayableStatus.NearCreditLimit => "Near Credit Limit",
                    SupplierPayableStatus.OverCreditLimit => "Over Credit Limit",
                    SupplierPayableStatus.PaymentOverdue => "Payment Overdue",
                    _ => status.ToString()
                },
                CompanyBalances = companySummaries
            });
        }

        return summaries;
    }

    public async Task<SupplierPayableSummaryDto> GetSupplierApSummaryByIdAsync(
        Guid supplierId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} not found.");

        var summaries = await GetSupplierSummariesAsync(supplier.Code, companyId, activeOnly: false, cancellationToken);
        var summary = summaries.FirstOrDefault(s => s.SupplierId == supplierId);
        return summary ?? throw new KeyNotFoundException($"Summary for supplier {supplierId} could not be calculated.");
    }

    // ==========================================
    // INVOICES
    // ==========================================

    public async Task<List<SupplierInvoiceDto>> GetInvoicesAsync(
        Guid? supplierId,
        Guid? companyId,
        Guid? branchId,
        SupplierInvoiceStatus? status,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SupplierInvoices
            .Include(i => i.Company)
            .Include(i => i.Branch)
            .Include(i => i.Supplier)
            .Include(i => i.PurchaseReceipt)
            .Include(i => i.PaymentAllocations)
                .ThenInclude(a => a.SupplierPayment)
            .AsQueryable();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(i => i.SupplierId == supplierId.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(i => i.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(i => i.BranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(i => i.InvoiceDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(i => i.InvoiceDate <= toDate.Value);

        var list = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync(cancellationToken);
        return list.Select(MapSupplierInvoiceDto).ToList();
    }

    public async Task<SupplierInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await _context.SupplierInvoices
            .Include(i => i.Company)
            .Include(i => i.Branch)
            .Include(i => i.Supplier)
            .Include(i => i.PurchaseReceipt)
            .Include(i => i.PaymentAllocations)
                .ThenInclude(a => a.SupplierPayment)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier invoice {id} not found.");

        return MapSupplierInvoiceDto(invoice);
    }

    public async Task<List<SupplierInvoiceDto>> GetOutstandingInvoicesAsync(
        Guid supplierId,
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var invoices = await _context.SupplierInvoices
            .Include(i => i.Company)
            .Include(i => i.Branch)
            .Include(i => i.Supplier)
            .Include(i => i.PurchaseReceipt)
            .Where(i => i.SupplierId == supplierId &&
                        i.CompanyId == companyId &&
                        i.Status != SupplierInvoiceStatus.Cancelled &&
                        i.BalanceDue > 0)
            .OrderBy(i => i.InvoiceDate)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

        return invoices.Select(MapSupplierInvoiceDto).ToList();
    }

    public async Task<SupplierInvoiceDto> PostSupplierInvoiceAsync(
        CreateSupplierInvoiceRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (string.IsNullOrWhiteSpace(request.SupplierInvoiceNumber))
            throw new ArgumentException("Supplier invoice number is mandatory.", nameof(request.SupplierInvoiceNumber));

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var branch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId, cancellationToken)
            ?? throw new KeyNotFoundException($"Branch {request.BranchId} not found.");

        if (branch.CompanyId != company.Id)
            throw new InvalidOperationException($"Branch '{branch.Name}' does not belong to company '{company.TradeName ?? company.LegalName}'.");

        var cleanInvoiceNum = request.SupplierInvoiceNumber.Trim();

        // Prevent accidental duplicate vendor invoices for the same company and supplier
        var duplicateExists = await _context.SupplierInvoices
            .AnyAsync(i => i.CompanyId == request.CompanyId &&
                           i.SupplierId == request.SupplierId &&
                           i.SupplierInvoiceNumber.ToLower() == cleanInvoiceNum.ToLower(),
                           cancellationToken);

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                $"Supplier invoice number '{cleanInvoiceNum}' has already been posted for supplier '{supplier.Name}' under '{company.TradeName ?? company.LegalName}'.");
        }

        // Idempotency check if linked to a purchase receipt
        if (request.PurchaseReceiptId.HasValue)
        {
            var existingByReceipt = await _context.SupplierInvoices
                .Include(i => i.Company)
                .Include(i => i.Branch)
                .Include(i => i.Supplier)
                .FirstOrDefaultAsync(i => i.PurchaseReceiptId == request.PurchaseReceiptId.Value, cancellationToken);

            if (existingByReceipt != null)
                return MapSupplierInvoiceDto(existingByReceipt);
        }

        var count = await _context.SupplierInvoices.CountAsync(cancellationToken);
        var internalNumber = $"AP-INV-{DateTime.UtcNow:yyyyMM}-{(count + 1):D4}";

        var creditDays = request.CreditPeriodDays ?? (supplier.CreditPeriodDays > 0 ? supplier.CreditPeriodDays : 30);
        var dueDate = request.DueDate ?? request.InvoiceDate.AddDays(creditDays);

        var invoice = new SupplierInvoice
        {
            TenantId = tenantId,
            CompanyId = company.Id,
            BranchId = branch.Id,
            SupplierId = supplier.Id,
            PurchaseReceiptId = request.PurchaseReceiptId,
            SupplierInvoiceNumber = cleanInvoiceNum,
            InternalInvoiceNumber = internalNumber,
            InvoiceDate = request.InvoiceDate,
            DueDate = dueDate,
            SubTotal = request.SubTotal,
            DiscountAmount = request.DiscountAmount,
            TaxableAmount = request.TaxableAmount,
            TaxAmount = request.TaxAmount,
            OtherCharges = request.OtherCharges,
            GrandTotal = request.GrandTotal,
            PaidAmount = 0.00m,
            BalanceDue = request.GrandTotal,
            Status = SupplierInvoiceStatus.Posted,
            Notes = request.Notes,
            CreatedByUserId = userId
        };

        // Query last running balance for this supplier & company in AP ledger
        var lastLedgerEntry = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == supplier.Id && l.CompanyId == company.Id)
            .OrderByDescending(l => l.EntryDate)
            .ThenByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var lastBalance = lastLedgerEntry?.RunningBalance ?? 0.00m;
        var newRunningBalance = lastBalance + invoice.GrandTotal; // Credit increases AP liability

        var ledgerEntry = new SupplierPayableLedger
        {
            TenantId = tenantId,
            CompanyId = company.Id,
            BranchId = branch.Id,
            SupplierId = supplier.Id,
            SupplierInvoice = invoice,
            EntryType = PayableEntryType.InvoiceCredit,
            EntryDate = invoice.InvoiceDate,
            ReferenceNumber = internalNumber,
            DebitAmount = 0.00m,
            CreditAmount = invoice.GrandTotal,
            RunningBalance = newRunningBalance,
            Description = $"Supplier invoice {cleanInvoiceNum} posted ({company.TradeName ?? company.LegalName})",
            CreatedByUserId = userId
        };

        invoice.LedgerEntries.Add(ledgerEntry);

        // Update overall supplier outstanding balance for compatibility
        supplier.OutstandingBalance += invoice.GrandTotal;

        await _context.SupplierInvoices.AddAsync(invoice, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<SupplierInvoiceDto> PostSupplierInvoiceFromReceiptAsync(
        Guid purchaseReceiptId,
        string? supplierInvoiceNumber = null,
        DateTime? dueDate = null,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var receipt = await _context.PurchaseReceipts
            .Include(r => r.Branch)
            .Include(r => r.Supplier)
            .FirstOrDefaultAsync(r => r.Id == purchaseReceiptId, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase receipt {purchaseReceiptId} not found.");

        if (receipt.Branch == null)
            throw new InvalidOperationException($"Receipt branch could not be resolved.");

        // Idempotency: return existing invoice if already posted
        var existing = await _context.SupplierInvoices
            .Include(i => i.Company)
            .Include(i => i.Branch)
            .Include(i => i.Supplier)
            .FirstOrDefaultAsync(i => i.PurchaseReceiptId == purchaseReceiptId, cancellationToken);

        if (existing != null)
            return MapSupplierInvoiceDto(existing);

        var invoiceNum = !string.IsNullOrWhiteSpace(supplierInvoiceNumber)
            ? supplierInvoiceNumber.Trim()
            : (!string.IsNullOrWhiteSpace(receipt.SupplierInvoiceNumber) ? receipt.SupplierInvoiceNumber.Trim() : receipt.ReceiptNumber);

        var createReq = new CreateSupplierInvoiceRequest
        {
            CompanyId = receipt.Branch.CompanyId,
            BranchId = receipt.BranchId,
            SupplierId = receipt.SupplierId,
            PurchaseReceiptId = receipt.Id,
            SupplierInvoiceNumber = invoiceNum,
            InvoiceDate = receipt.ReceiptDate,
            DueDate = dueDate,
            SubTotal = receipt.SubTotal,
            DiscountAmount = 0.00m,
            TaxableAmount = receipt.SubTotal,
            TaxAmount = receipt.TaxAmount,
            OtherCharges = 0.00m,
            GrandTotal = receipt.TotalAmount,
            Notes = $"Generated from purchase receipt {receipt.ReceiptNumber}"
        };

        return await PostSupplierInvoiceAsync(createReq, userId, cancellationToken);
    }

    // ==========================================
    // PAYMENTS & ALLOCATIONS
    // ==========================================

    public async Task<SupplierPaymentDto> RecordPaymentVoucherAsync(
        RecordSupplierPaymentVoucherRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0)
            throw new ArgumentException("Payment voucher amount must be greater than zero.", nameof(request.Amount));

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        Branch? branch = null;
        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken);
            if (branch != null && branch.CompanyId != company.Id)
                throw new InvalidOperationException($"Branch '{branch.Name}' does not belong to company '{company.TradeName ?? company.LegalName}'.");
        }

        var count = await _context.SupplierPayments.CountAsync(cancellationToken);
        var paymentNumber = $"AP-PAY-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var payment = new SupplierPayment
        {
            TenantId = tenantId,
            CompanyId = company.Id,
            BranchId = request.BranchId,
            SupplierId = supplier.Id,
            PaymentNumber = paymentNumber,
            PaymentDate = request.PaymentDate ?? DateTime.UtcNow,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            ReferenceNumber = request.ReferenceNumber,
            Notes = request.Notes,
            Status = SupplierPaymentStatus.Active,
            CreatedByUserId = userId
        };

        decimal totalAllocated = 0m;

        // Manual Allocations
        if (request.Allocations != null && request.Allocations.Any())
        {
            var reqSum = request.Allocations.Sum(a => a.Amount);
            if (reqSum > request.Amount)
                throw new InvalidOperationException($"Total invoice allocations ({reqSum:N2}) exceed payment voucher amount ({request.Amount:N2}).");

            foreach (var allocReq in request.Allocations)
            {
                if (allocReq.Amount <= 0)
                    continue;

                var invoice = await _context.SupplierInvoices
                    .FirstOrDefaultAsync(i => i.Id == allocReq.SupplierInvoiceId, cancellationToken)
                    ?? throw new KeyNotFoundException($"Supplier invoice {allocReq.SupplierInvoiceId} not found.");

                // Enforce Multi-Company AP Isolation
                if (invoice.CompanyId != company.Id)
                {
                    throw new InvalidOperationException(
                        $"Cross-company payment allocation is forbidden. Invoice {invoice.SupplierInvoiceNumber} belongs to another company.");
                }

                if (invoice.SupplierId != supplier.Id)
                {
                    throw new InvalidOperationException(
                        $"Invoice {invoice.SupplierInvoiceNumber} belongs to a different supplier.");
                }

                if (allocReq.Amount > invoice.BalanceDue)
                {
                    throw new InvalidOperationException(
                        $"Allocation amount ({allocReq.Amount:N2}) exceeds invoice balance due ({invoice.BalanceDue:N2}) for invoice {invoice.SupplierInvoiceNumber}.");
                }

                invoice.BalanceDue -= allocReq.Amount;
                invoice.PaidAmount += allocReq.Amount;
                invoice.Status = invoice.BalanceDue == 0 ? SupplierInvoiceStatus.Paid : SupplierInvoiceStatus.PartiallyPaid;

                payment.Allocations.Add(new SupplierPaymentAllocation
                {
                    TenantId = tenantId,
                    SupplierPayment = payment,
                    SupplierInvoice = invoice,
                    AllocatedAmount = allocReq.Amount,
                    AllocationDate = payment.PaymentDate,
                    IsReversed = false
                });

                totalAllocated += allocReq.Amount;
            }
        }
        else if (request.AutoAllocateFIFO)
        {
            // Auto Allocate FIFO to oldest outstanding invoices for this supplier and company
            var openInvoices = await _context.SupplierInvoices
                .Where(i => i.SupplierId == supplier.Id &&
                            i.CompanyId == company.Id &&
                            i.Status != SupplierInvoiceStatus.Cancelled &&
                            i.BalanceDue > 0)
                .OrderBy(i => i.InvoiceDate)
                .ThenBy(i => i.CreatedAt)
                .ToListAsync(cancellationToken);

            var remainingToAllocate = request.Amount;

            foreach (var invoice in openInvoices)
            {
                if (remainingToAllocate <= 0)
                    break;

                var allocAmount = Math.Min(invoice.BalanceDue, remainingToAllocate);
                invoice.BalanceDue -= allocAmount;
                invoice.PaidAmount += allocAmount;
                invoice.Status = invoice.BalanceDue == 0 ? SupplierInvoiceStatus.Paid : SupplierInvoiceStatus.PartiallyPaid;

                payment.Allocations.Add(new SupplierPaymentAllocation
                {
                    TenantId = tenantId,
                    SupplierPayment = payment,
                    SupplierInvoice = invoice,
                    AllocatedAmount = allocAmount,
                    AllocationDate = payment.PaymentDate,
                    IsReversed = false
                });

                totalAllocated += allocAmount;
                remainingToAllocate -= allocAmount;
            }
        }

        payment.AllocatedAmount = totalAllocated;
        payment.UnallocatedAmount = payment.Amount - totalAllocated; // Excess is preserved as supplier advance

        // AP Ledger entry
        var lastLedgerEntry = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == supplier.Id && l.CompanyId == company.Id)
            .OrderByDescending(l => l.EntryDate)
            .ThenByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var lastBalance = lastLedgerEntry?.RunningBalance ?? 0.00m;
        var newRunningBalance = lastBalance - payment.Amount; // Debit reduces AP liability

        var ledgerEntry = new SupplierPayableLedger
        {
            TenantId = tenantId,
            CompanyId = company.Id,
            BranchId = request.BranchId ?? Guid.Empty,
            SupplierId = supplier.Id,
            SupplierPayment = payment,
            EntryType = PayableEntryType.PaymentDebit,
            EntryDate = payment.PaymentDate,
            ReferenceNumber = paymentNumber,
            DebitAmount = payment.Amount,
            CreditAmount = 0.00m,
            RunningBalance = newRunningBalance,
            Description = payment.UnallocatedAmount > 0 && payment.AllocatedAmount == 0
                ? $"Supplier advance payment ({company.TradeName ?? company.LegalName})"
                : $"Supplier payment voucher {paymentNumber} ({company.TradeName ?? company.LegalName})",
            CreatedByUserId = userId
        };

        payment.LedgerEntries.Add(ledgerEntry);

        // Update overall supplier outstanding balance for compatibility
        supplier.OutstandingBalance -= payment.Amount;

        await _context.SupplierPayments.AddAsync(payment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPaymentByIdAsync(payment.Id, cancellationToken);
    }

    public async Task<List<SupplierPaymentDto>> GetPaymentsAsync(
        Guid? supplierId,
        Guid? companyId,
        Guid? branchId,
        SupplierPaymentStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SupplierPayments
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.Supplier)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.SupplierInvoice)
            .AsQueryable();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(p => p.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(p => p.BranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var list = await query.OrderByDescending(p => p.PaymentDate).ToListAsync(cancellationToken);
        return list.Select(MapSupplierPaymentDto).ToList();
    }

    public async Task<SupplierPaymentDto> GetPaymentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var payment = await _context.SupplierPayments
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.Supplier)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.SupplierInvoice)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier payment {id} not found.");

        return MapSupplierPaymentDto(payment);
    }

    public async Task<SupplierPaymentDto> ReversePaymentAsync(
        Guid paymentId,
        ReverseSupplierPaymentRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reversal reason is mandatory.", nameof(request.Reason));

        var payment = await _context.SupplierPayments
            .Include(p => p.Company)
            .Include(p => p.Supplier)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.SupplierInvoice)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier payment {paymentId} not found.");

        if (payment.Status == SupplierPaymentStatus.Reversed)
            throw new InvalidOperationException($"Supplier payment {payment.PaymentNumber} has already been reversed.");

        payment.Status = SupplierPaymentStatus.Reversed;
        payment.ReversedAt = DateTime.UtcNow;
        payment.ReversedByUserId = userId;
        payment.ReversalReason = request.Reason.Trim();

        // Restore affected invoice balances
        foreach (var alloc in payment.Allocations.Where(a => !a.IsReversed))
        {
            alloc.IsReversed = true;
            alloc.ReversedAt = DateTime.UtcNow;

            if (alloc.SupplierInvoice != null)
            {
                alloc.SupplierInvoice.BalanceDue += alloc.AllocatedAmount;
                alloc.SupplierInvoice.PaidAmount -= alloc.AllocatedAmount;

                alloc.SupplierInvoice.Status = alloc.SupplierInvoice.BalanceDue == alloc.SupplierInvoice.GrandTotal
                    ? SupplierInvoiceStatus.Posted
                    : SupplierInvoiceStatus.PartiallyPaid;
            }
        }

        // Ledger reversal entry
        var lastLedgerEntry = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == payment.SupplierId && l.CompanyId == payment.CompanyId)
            .OrderByDescending(l => l.EntryDate)
            .ThenByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var lastBalance = lastLedgerEntry?.RunningBalance ?? 0.00m;
        var newRunningBalance = lastBalance + payment.Amount; // Credit restores AP liability

        var ledgerEntry = new SupplierPayableLedger
        {
            TenantId = tenantId,
            CompanyId = payment.CompanyId,
            BranchId = payment.BranchId ?? Guid.Empty,
            SupplierId = payment.SupplierId,
            SupplierPaymentId = payment.Id,
            EntryType = PayableEntryType.PaymentReversalCredit,
            EntryDate = DateTime.UtcNow,
            ReferenceNumber = $"REV-{payment.PaymentNumber}",
            DebitAmount = 0.00m,
            CreditAmount = payment.Amount,
            RunningBalance = newRunningBalance,
            Description = $"Reversal of payment voucher {payment.PaymentNumber}: {payment.ReversalReason}",
            CreatedByUserId = userId
        };

        await _context.SupplierPayableLedgers.AddAsync(ledgerEntry, cancellationToken);

        // Restore overall supplier balance
        if (payment.Supplier != null)
        {
            payment.Supplier.OutstandingBalance += payment.Amount;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await GetPaymentByIdAsync(payment.Id, cancellationToken);
    }

    public async Task<SupplierPaymentAllocationDto> AllocateAdvanceAsync(
        AllocateSupplierAdvanceRequest request,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Amount <= 0)
            throw new ArgumentException("Allocation amount must be greater than zero.", nameof(request.Amount));

        var payment = await _context.SupplierPayments
            .FirstOrDefaultAsync(p => p.Id == request.SupplierPaymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier payment {request.SupplierPaymentId} not found.");

        if (payment.Status == SupplierPaymentStatus.Reversed)
            throw new InvalidOperationException($"Cannot allocate from a reversed payment voucher.");

        if (payment.UnallocatedAmount < request.Amount)
        {
            throw new InvalidOperationException(
                $"Requested allocation ({request.Amount:N2}) exceeds available unallocated advance balance ({payment.UnallocatedAmount:N2}).");
        }

        var invoice = await _context.SupplierInvoices
            .FirstOrDefaultAsync(i => i.Id == request.SupplierInvoiceId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier invoice {request.SupplierInvoiceId} not found.");

        // Enforce Multi-Company AP Isolation
        if (invoice.CompanyId != payment.CompanyId)
        {
            throw new InvalidOperationException("Cross-company advance allocation is forbidden.");
        }

        if (invoice.SupplierId != payment.SupplierId)
        {
            throw new InvalidOperationException("Invoice and advance payment belong to different suppliers.");
        }

        if (request.Amount > invoice.BalanceDue)
        {
            throw new InvalidOperationException(
                $"Allocation amount ({request.Amount:N2}) exceeds invoice balance due ({invoice.BalanceDue:N2}).");
        }

        invoice.BalanceDue -= request.Amount;
        invoice.PaidAmount += request.Amount;
        invoice.Status = invoice.BalanceDue == 0 ? SupplierInvoiceStatus.Paid : SupplierInvoiceStatus.PartiallyPaid;

        payment.AllocatedAmount += request.Amount;
        payment.UnallocatedAmount -= request.Amount;

        var allocation = new SupplierPaymentAllocation
        {
            TenantId = tenantId,
            SupplierPaymentId = payment.Id,
            SupplierInvoiceId = invoice.Id,
            AllocatedAmount = request.Amount,
            AllocationDate = DateTime.UtcNow,
            IsReversed = false
        };

        await _context.SupplierPaymentAllocations.AddAsync(allocation, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new SupplierPaymentAllocationDto
        {
            Id = allocation.Id,
            SupplierPaymentId = payment.Id,
            PaymentNumber = payment.PaymentNumber,
            SupplierInvoiceId = invoice.Id,
            SupplierInvoiceNumber = invoice.SupplierInvoiceNumber,
            InternalInvoiceNumber = invoice.InternalInvoiceNumber,
            AllocatedAmount = allocation.AllocatedAmount,
            AllocationDate = allocation.AllocationDate,
            IsReversed = allocation.IsReversed
        };
    }

    // ==========================================
    // LEDGER & STATEMENTS
    // ==========================================

    public async Task<List<SupplierPayableLedgerDto>> GetPayableLedgerAsync(
        Guid supplierId,
        Guid companyId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SupplierPayableLedgers
            .Include(l => l.Company)
            .Include(l => l.Branch)
            .Where(l => l.SupplierId == supplierId && l.CompanyId == companyId)
            .AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(l => l.EntryDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(l => l.EntryDate <= toDate.Value);

        var list = await query
            .OrderBy(l => l.EntryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        return list.Select(l => new SupplierPayableLedgerDto
        {
            Id = l.Id,
            SupplierId = l.SupplierId,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.TradeName ?? l.Company?.LegalName ?? string.Empty,
            BranchId = l.BranchId,
            BranchName = l.Branch?.Name ?? string.Empty,
            SupplierInvoiceId = l.SupplierInvoiceId,
            SupplierPaymentId = l.SupplierPaymentId,
            SupplierReturnId = l.SupplierReturnId,
            EntryType = l.EntryType,
            EntryTypeName = l.EntryType.ToString(),
            EntryDate = l.EntryDate,
            ReferenceNumber = l.ReferenceNumber,
            DebitAmount = l.DebitAmount,
            CreditAmount = l.CreditAmount,
            RunningBalance = l.RunningBalance,
            Description = l.Description,
            CreatedAt = l.CreatedAt
        }).ToList();
    }

    public async Task<SupplierStatementDto> GetSupplierStatementAsync(
        SupplierStatementRequest request,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var fromDate = request.FromDate ?? DateTime.UtcNow.AddMonths(-1);
        var toDate = request.ToDate ?? DateTime.UtcNow;

        // Compute opening balance before fromDate
        var priorEntries = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == supplier.Id &&
                        l.CompanyId == company.Id &&
                        l.EntryDate < fromDate)
            .OrderBy(l => l.EntryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        var openingBalance = priorEntries.Any() ? priorEntries.Last().RunningBalance : 0.00m;

        // Period entries
        var periodEntries = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == supplier.Id &&
                        l.CompanyId == company.Id &&
                        l.EntryDate >= fromDate &&
                        l.EntryDate <= toDate)
            .OrderBy(l => l.EntryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        var statementLines = new List<SupplierStatementLineDto>();
        var currentBalance = openingBalance;
        decimal totalDebits = 0m;
        decimal totalCredits = 0m;

        foreach (var entry in periodEntries)
        {
            currentBalance += (entry.CreditAmount - entry.DebitAmount);
            totalDebits += entry.DebitAmount;
            totalCredits += entry.CreditAmount;

            statementLines.Add(new SupplierStatementLineDto
            {
                Date = entry.EntryDate,
                DocumentNumber = entry.ReferenceNumber,
                EntryType = entry.EntryType.ToString(),
                Description = entry.Description,
                Debit = entry.DebitAmount,
                Credit = entry.CreditAmount,
                Balance = currentBalance
            });
        }

        var companyAddress = string.Join(", ", new[] { company.AddressLine1, company.AddressLine2, company.City, company.State, company.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)));

        return new SupplierStatementDto
        {
            SellerCompanyName = company.TradeName ?? company.LegalName,
            SellerGSTIN = company.GSTIN ?? string.Empty,
            SellerAddress = companyAddress,
            SellerPhone = company.Phone ?? string.Empty,
            SellerEmail = company.Email ?? string.Empty,
            SupplierId = supplier.Id,
            SupplierName = supplier.Name,
            SupplierCode = supplier.Code,
            SupplierGSTIN = supplier.GSTIN,
            SupplierPhone = supplier.Phone,
            SupplierAddress = supplier.Address,
            FromDate = fromDate,
            ToDate = toDate,
            GeneratedAt = DateTime.UtcNow,
            OpeningBalance = openingBalance,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            ClosingBalance = currentBalance,
            Lines = statementLines
        };
    }

    // ==========================================
    // AGING REPORT
    // ==========================================

    public async Task<SupplierAgingReportDto> GetAgingReportAsync(
        Guid? companyId,
        DateTime? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var date = asOfDate ?? DateTime.UtcNow;

        var query = _context.SupplierInvoices
            .Include(i => i.Supplier)
            .Include(i => i.Company)
            .Where(i => i.Status != SupplierInvoiceStatus.Cancelled && i.BalanceDue > 0);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(i => i.CompanyId == companyId.Value);

        var invoices = await query.ToListAsync(cancellationToken);

        var activePayments = await _context.SupplierPayments
            .Where(p => p.Status == SupplierPaymentStatus.Active && p.UnallocatedAmount > 0)
            .ToListAsync(cancellationToken);

        decimal totalPayable = 0m;
        decimal totalCurrent = 0m;
        decimal total1To30 = 0m;
        decimal total31To60 = 0m;
        decimal total61To90 = 0m;
        decimal total90Plus = 0m;

        var supplierGroups = invoices.GroupBy(i => new { i.SupplierId, i.CompanyId });
        var breakdown = new List<SupplierAgingItemDto>();

        foreach (var group in supplierGroups)
        {
            var first = group.First();
            decimal groupTotal = 0m;
            decimal groupCurrent = 0m;
            decimal group1To30 = 0m;
            decimal group31To60 = 0m;
            decimal group61To90 = 0m;
            decimal group90Plus = 0m;

            foreach (var inv in group)
            {
                groupTotal += inv.BalanceDue;

                if (inv.DueDate >= date)
                {
                    groupCurrent += inv.BalanceDue;
                }
                else
                {
                    var overdueDays = (date - inv.DueDate).Days;
                    if (overdueDays <= 30)
                        group1To30 += inv.BalanceDue;
                    else if (overdueDays <= 60)
                        group31To60 += inv.BalanceDue;
                    else if (overdueDays <= 90)
                        group61To90 += inv.BalanceDue;
                    else
                        group90Plus += inv.BalanceDue;
                }
            }

            var advance = activePayments
                .Where(p => p.SupplierId == first.SupplierId && p.CompanyId == first.CompanyId)
                .Sum(p => p.UnallocatedAmount);

            breakdown.Add(new SupplierAgingItemDto
            {
                SupplierId = first.SupplierId,
                SupplierName = first.Supplier?.Name ?? string.Empty,
                CompanyId = first.CompanyId,
                CompanyName = first.Company?.TradeName ?? first.Company?.LegalName ?? string.Empty,
                TotalPayable = groupTotal,
                CurrentNotDue = groupCurrent,
                Days1To30 = group1To30,
                Days31To60 = group31To60,
                Days61To90 = group61To90,
                Days90Plus = group90Plus,
                TotalAdvance = advance
            });

            totalPayable += groupTotal;
            totalCurrent += groupCurrent;
            total1To30 += group1To30;
            total31To60 += group31To60;
            total61To90 += group61To90;
            total90Plus += group90Plus;
        }

        return new SupplierAgingReportDto
        {
            AsOfDate = date,
            TotalPayable = totalPayable,
            CurrentNotDue = totalCurrent,
            Days1To30 = total1To30,
            Days31To60 = total31To60,
            Days61To90 = total61To90,
            Days90Plus = total90Plus,
            SupplierBreakdown = breakdown.OrderByDescending(b => b.TotalPayable).ToList()
        };
    }

    // ==========================================
    // PURCHASE RETURNS / CREDIT NOTES
    // ==========================================

    public async Task<SupplierPayableLedgerDto?> PostPurchaseReturnCreditNoteAsync(
        Guid supplierReturnId,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var returnDoc = await _context.SupplierReturns
            .Include(r => r.Branch)
                .ThenInclude(b => b!.Company)
            .Include(r => r.Supplier)
            .FirstOrDefaultAsync(r => r.Id == supplierReturnId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier return {supplierReturnId} not found.");

        if (returnDoc.Branch == null)
            throw new InvalidOperationException("Branch on return document is not loaded.");

        var companyId = returnDoc.Branch.CompanyId;

        // Idempotency check: don't post to AP twice
        var existing = await _context.SupplierPayableLedgers
            .Include(l => l.Company)
            .Include(l => l.Branch)
            .FirstOrDefaultAsync(l => l.SupplierReturnId == supplierReturnId, cancellationToken);

        if (existing != null)
        {
            return new SupplierPayableLedgerDto
            {
                Id = existing.Id,
                SupplierId = existing.SupplierId,
                CompanyId = existing.CompanyId,
                CompanyName = existing.Company?.TradeName ?? existing.Company?.LegalName ?? string.Empty,
                BranchId = existing.BranchId,
                BranchName = existing.Branch?.Name ?? string.Empty,
                SupplierReturnId = existing.SupplierReturnId,
                EntryType = existing.EntryType,
                EntryTypeName = existing.EntryType.ToString(),
                EntryDate = existing.EntryDate,
                ReferenceNumber = existing.ReferenceNumber,
                DebitAmount = existing.DebitAmount,
                CreditAmount = existing.CreditAmount,
                RunningBalance = existing.RunningBalance,
                Description = existing.Description,
                CreatedAt = existing.CreatedAt
            };
        }

        // If linked to an invoice, reduce its balance due
        if (returnDoc.SupplierInvoiceId.HasValue)
        {
            var invoice = await _context.SupplierInvoices
                .FirstOrDefaultAsync(i => i.Id == returnDoc.SupplierInvoiceId.Value, cancellationToken);

            if (invoice != null)
            {
                var deduction = Math.Min(invoice.BalanceDue, returnDoc.TotalAmount);
                invoice.BalanceDue -= deduction;
                invoice.Status = invoice.BalanceDue == 0 ? SupplierInvoiceStatus.Paid : SupplierInvoiceStatus.PartiallyPaid;
            }
        }

        // Ledger entry
        var lastLedgerEntry = await _context.SupplierPayableLedgers
            .Where(l => l.SupplierId == returnDoc.SupplierId && l.CompanyId == companyId)
            .OrderByDescending(l => l.EntryDate)
            .ThenByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var lastBalance = lastLedgerEntry?.RunningBalance ?? 0.00m;
        var newRunningBalance = lastBalance - returnDoc.TotalAmount; // Debit reduces AP liability

        var ledgerEntry = new SupplierPayableLedger
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = returnDoc.BranchId,
            SupplierId = returnDoc.SupplierId,
            SupplierReturnId = returnDoc.Id,
            EntryType = PayableEntryType.ReturnDebit,
            EntryDate = returnDoc.ReturnDate,
            ReferenceNumber = returnDoc.ReturnNumber,
            DebitAmount = returnDoc.TotalAmount,
            CreditAmount = 0.00m,
            RunningBalance = newRunningBalance,
            Description = $"Supplier return credit note: {returnDoc.Reason}",
            CreatedByUserId = userId
        };

        await _context.SupplierPayableLedgers.AddAsync(ledgerEntry, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new SupplierPayableLedgerDto
        {
            Id = ledgerEntry.Id,
            SupplierId = ledgerEntry.SupplierId,
            CompanyId = ledgerEntry.CompanyId,
            CompanyName = returnDoc.Branch?.Company?.TradeName ?? returnDoc.Branch?.Company?.LegalName ?? string.Empty,
            BranchId = ledgerEntry.BranchId,
            BranchName = returnDoc.Branch?.Name ?? string.Empty,
            SupplierReturnId = ledgerEntry.SupplierReturnId,
            EntryType = ledgerEntry.EntryType,
            EntryTypeName = ledgerEntry.EntryType.ToString(),
            EntryDate = ledgerEntry.EntryDate,
            ReferenceNumber = ledgerEntry.ReferenceNumber,
            DebitAmount = ledgerEntry.DebitAmount,
            CreditAmount = ledgerEntry.CreditAmount,
            RunningBalance = ledgerEntry.RunningBalance,
            Description = ledgerEntry.Description,
            CreatedAt = ledgerEntry.CreatedAt
        };
    }

    // ==========================================
    // HELPER MAPPERS
    // ==========================================

    private static SupplierInvoiceDto MapSupplierInvoiceDto(SupplierInvoice i)
    {
        var now = DateTime.UtcNow;
        var overdueDays = (i.BalanceDue > 0 && now > i.DueDate) ? (now - i.DueDate).Days : 0;

        return new SupplierInvoiceDto
        {
            Id = i.Id,
            CompanyId = i.CompanyId,
            CompanyName = i.Company?.TradeName ?? i.Company?.LegalName ?? string.Empty,
            BranchId = i.BranchId,
            BranchName = i.Branch?.Name ?? string.Empty,
            SupplierId = i.SupplierId,
            SupplierName = i.Supplier?.Name ?? string.Empty,
            PurchaseReceiptId = i.PurchaseReceiptId,
            PurchaseReceiptNumber = i.PurchaseReceipt?.ReceiptNumber,
            SupplierInvoiceNumber = i.SupplierInvoiceNumber,
            InternalInvoiceNumber = i.InternalInvoiceNumber,
            InvoiceDate = i.InvoiceDate,
            DueDate = i.DueDate,
            SubTotal = i.SubTotal,
            DiscountAmount = i.DiscountAmount,
            TaxableAmount = i.TaxableAmount,
            TaxAmount = i.TaxAmount,
            OtherCharges = i.OtherCharges,
            GrandTotal = i.GrandTotal,
            PaidAmount = i.PaidAmount,
            BalanceDue = i.BalanceDue,
            Status = i.Status,
            StatusName = i.Status.ToString(),
            Notes = i.Notes,
            OverdueDays = overdueDays,
            CreatedAt = i.CreatedAt,
            Allocations = i.PaymentAllocations?.Select(a => new SupplierPaymentAllocationDto
            {
                Id = a.Id,
                SupplierPaymentId = a.SupplierPaymentId,
                PaymentNumber = a.SupplierPayment?.PaymentNumber ?? string.Empty,
                SupplierInvoiceId = a.SupplierInvoiceId,
                SupplierInvoiceNumber = i.SupplierInvoiceNumber,
                InternalInvoiceNumber = i.InternalInvoiceNumber,
                AllocatedAmount = a.AllocatedAmount,
                AllocationDate = a.AllocationDate,
                IsReversed = a.IsReversed,
                ReversedAt = a.ReversedAt
            }).ToList() ?? new()
        };
    }

    private static SupplierPaymentDto MapSupplierPaymentDto(SupplierPayment p)
    {
        return new SupplierPaymentDto
        {
            Id = p.Id,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier?.Name ?? string.Empty,
            CompanyId = p.CompanyId,
            CompanyName = p.Company?.TradeName ?? p.Company?.LegalName ?? string.Empty,
            BranchId = p.BranchId,
            BranchName = p.Branch?.Name,
            PaymentNumber = p.PaymentNumber,
            PaymentDate = p.PaymentDate,
            Amount = p.Amount,
            AllocatedAmount = p.AllocatedAmount,
            UnallocatedAmount = p.UnallocatedAmount,
            PaymentMethod = p.PaymentMethod,
            PaymentMethodName = p.PaymentMethod.ToString(),
            ReferenceNumber = p.ReferenceNumber,
            Notes = p.Notes,
            Status = p.Status,
            StatusName = p.Status.ToString(),
            ReversedAt = p.ReversedAt,
            ReversalReason = p.ReversalReason,
            Allocations = p.Allocations?.Select(a => new SupplierPaymentAllocationDto
            {
                Id = a.Id,
                SupplierPaymentId = p.Id,
                PaymentNumber = p.PaymentNumber,
                SupplierInvoiceId = a.SupplierInvoiceId,
                SupplierInvoiceNumber = a.SupplierInvoice?.SupplierInvoiceNumber ?? string.Empty,
                InternalInvoiceNumber = a.SupplierInvoice?.InternalInvoiceNumber ?? string.Empty,
                AllocatedAmount = a.AllocatedAmount,
                AllocationDate = a.AllocationDate,
                IsReversed = a.IsReversed,
                ReversedAt = a.ReversedAt
            }).ToList() ?? new()
        };
    }
}
