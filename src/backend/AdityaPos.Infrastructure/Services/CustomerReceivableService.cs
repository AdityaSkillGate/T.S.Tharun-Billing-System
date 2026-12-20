using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class CustomerReceivableService : ICustomerReceivableService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CustomerReceivableService(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _tenantService = tenantService ?? throw new ArgumentNullException(nameof(tenantService));
    }

    private Guid RequireTenantId()
    {
        return _tenantService.TenantId
            ?? throw new InvalidOperationException("No active tenant context found.");
    }

    public async Task<CustomerReceivableSummaryDto> GetCustomerArSummaryAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        var openSales = await _context.Sales
            .Include(s => s.Branch)
            .Where(s => s.CustomerId == customerId && s.TenantId == tenantId && s.Status == SaleStatus.Completed && s.BalanceDue > 0)
            .ToListAsync(cancellationToken);

        var activePayments = await _context.CustomerPayments
            .Where(p => p.CustomerId == customerId && p.TenantId == tenantId && p.Status == CustomerPaymentStatus.Active && p.UnallocatedAmount > 0)
            .ToListAsync(cancellationToken);

        var companies = await _context.Companies
            .Where(c => c.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var branches = await _context.Branches
            .Include(b => b.Company)
            .Where(b => b.TenantId == tenantId && b.IsActive)
            .OrderBy(b => b.Name)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var totalOverdue = openSales
            .Where(s => s.DueDate.HasValue && s.DueDate.Value < now)
            .Sum(s => s.BalanceDue);

        var totalUnallocated = activePayments.Sum(p => p.UnallocatedAmount);

        var companyBalances = new List<CustomerCompanyBalanceDto>();
        foreach (var comp in companies)
        {
            var compOpenSales = openSales
                .Where(s => (s.CompanyId == comp.Id) || (s.Branch != null && s.Branch.CompanyId == comp.Id))
                .ToList();

            var compOutstanding = compOpenSales.Sum(s => s.BalanceDue);
            var compOverdue = compOpenSales
                .Where(s => s.DueDate.HasValue && s.DueDate.Value < now)
                .Sum(s => s.BalanceDue);

            var compUnallocated = activePayments
                .Where(p => p.CompanyId == comp.Id)
                .Sum(p => p.UnallocatedAmount);

            if (compOutstanding > 0 || compUnallocated > 0)
            {
                companyBalances.Add(new CustomerCompanyBalanceDto
                {
                    CompanyId = comp.Id,
                    CompanyName = comp.TradeName ?? comp.LegalName,
                    CompanyGstin = comp.GSTIN,
                    OutstandingBalance = compOutstanding,
                    OverdueBalance = compOverdue,
                    UnallocatedAdvance = compUnallocated
                });
            }
        }

        var branchBalances = new List<CustomerBranchBalanceDto>();
        foreach (var br in branches)
        {
            var brOpenSales = openSales.Where(s => s.BranchId == br.Id).ToList();
            var brOutstanding = brOpenSales.Sum(s => s.BalanceDue);
            var brOverdue = brOpenSales
                .Where(s => s.DueDate.HasValue && s.DueDate.Value < now)
                .Sum(s => s.BalanceDue);
            var brUnallocated = activePayments
                .Where(p => p.BranchId == br.Id)
                .Sum(p => p.UnallocatedAmount);

            var comp = br.Company;
            branchBalances.Add(new CustomerBranchBalanceDto
            {
                BranchId = br.Id,
                BranchName = br.Name,
                BranchCode = br.BranchCode,
                CompanyId = br.CompanyId,
                CompanyName = comp?.TradeName ?? comp?.LegalName ?? string.Empty,
                CompanyGstin = comp?.GSTIN,
                OutstandingBalance = brOutstanding,
                OverdueBalance = brOverdue,
                UnallocatedAdvance = brUnallocated
            });
        }

        var creditStatus = CustomerCreditStatus.GoodStanding;
        if (customer.IsCreditBlocked)
        {
            creditStatus = CustomerCreditStatus.Blocked;
        }
        else if (customer.CreditLimit > 0 && customer.OutstandingBalance > customer.CreditLimit)
        {
            creditStatus = CustomerCreditStatus.OverLimit;
        }
        else if (customer.CreditLimit > 0 && customer.OutstandingBalance >= customer.CreditLimit * 0.9m)
        {
            creditStatus = CustomerCreditStatus.NearLimit;
        }

        return new CustomerReceivableSummaryDto
        {
            CustomerId = customer.Id,
            CustomerCode = customer.Code,
            CustomerName = customer.Name,
            CustomerPhone = customer.Phone,
            CreditLimit = customer.CreditLimit,
            CreditDays = customer.CreditDays,
            IsCreditBlocked = customer.IsCreditBlocked,
            CreditStatus = creditStatus,
            CreditStatusName = FormatCreditStatusName(creditStatus),
            TotalOutstandingBalance = customer.OutstandingBalance,
            TotalOverdueBalance = totalOverdue,
            UnallocatedAdvanceBalance = totalUnallocated,
            NetReceivableBalance = customer.OutstandingBalance - totalUnallocated,
            CompanyBalances = companyBalances,
            BranchBalances = branchBalances
        };
    }

    public async Task<List<CustomerReceivableLedgerEntryDto>> GetCustomerLedgerAsync(
        Guid customerId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.CustomerReceivableLedgers
            .Include(l => l.Customer)
            .Include(l => l.Company)
            .Include(l => l.Branch)
            .Include(l => l.Sale)
            .Include(l => l.CustomerPayment)
            .Include(l => l.CreatedByUser)
            .Where(l => l.CustomerId == customerId && l.TenantId == tenantId);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(l => l.CompanyId == companyId.Value);
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(l => l.BranchId == branchId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(l => l.EntryDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(l => l.EntryDate <= toDate.Value);
        }

        var entries = await query
            .OrderBy(l => l.EntryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        return entries.Select(l => new CustomerReceivableLedgerEntryDto
        {
            Id = l.Id,
            CustomerId = l.CustomerId,
            CustomerName = l.Customer?.Name ?? string.Empty,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.TradeName ?? l.Company?.LegalName,
            BranchId = l.BranchId,
            BranchName = l.Branch?.Name,
            SaleId = l.SaleId,
            CustomerPaymentId = l.CustomerPaymentId,
            SalesReturnId = l.SalesReturnId,
            EntryType = l.EntryType,
            EntryTypeName = FormatEntryTypeName(l.EntryType),
            EntryDate = l.EntryDate,
            InvoiceDate = l.Sale?.InvoiceDate,
            PaymentMethodName = l.CustomerPayment != null
                ? l.CustomerPayment.PaymentMethod.ToString()
                : (l.Sale != null ? l.Sale.PrimaryPaymentMethod.ToString() : null),
            ReferenceNumber = l.ReferenceNumber,
            DebitAmount = l.DebitAmount,
            CreditAmount = l.CreditAmount,
            RunningBalance = l.RunningBalance,
            Description = l.Description,
            CreatedByUserId = l.CreatedByUserId,
            CreatedByUserName = l.CreatedByUser?.FullName ?? l.CreatedByUser?.Username
        }).ToList();
    }

    public async Task<List<CustomerOutstandingInvoiceDto>> GetCustomerOutstandingInvoicesAsync(
        Guid customerId,
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.Sales
            .Include(s => s.Company)
            .Include(s => s.Branch)
            .ThenInclude(b => b!.Company)
            .Include(s => s.PaymentAllocations)
            .Where(s => s.CustomerId == customerId && s.TenantId == tenantId && s.Status == SaleStatus.Completed && s.BalanceDue > 0);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(s => s.CompanyId == companyId.Value || (s.Branch != null && s.Branch.CompanyId == companyId.Value));
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        var sales = await query
            .OrderBy(s => s.InvoiceDate)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        return sales.Select(s =>
        {
            var comp = s.Company ?? s.Branch?.Company;
            var allocated = s.PaymentAllocations.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount);
            var daysOverdue = 0;
            var isOverdue = false;
            if (s.DueDate.HasValue && now > s.DueDate.Value)
            {
                daysOverdue = (int)(now.Date - s.DueDate.Value.Date).TotalDays;
                isOverdue = daysOverdue > 0;
            }

            return new CustomerOutstandingInvoiceDto
            {
                SaleId = s.Id,
                InvoiceNumber = s.InvoiceNumber,
                InvoiceDate = s.InvoiceDate,
                DueDate = s.DueDate,
                CompanyId = comp?.Id ?? Guid.Empty,
                CompanyName = comp?.TradeName ?? comp?.LegalName ?? string.Empty,
                CompanyGstin = comp?.GSTIN,
                BranchId = s.BranchId,
                BranchName = s.Branch?.Name ?? string.Empty,
                GrandTotal = s.GrandTotal,
                PaidAtSale = s.PaidAmount,
                AllocatedAmount = allocated,
                RemainingBalanceDue = s.BalanceDue,
                DaysOverdue = daysOverdue,
                IsOverdue = isOverdue
            };
        }).ToList();
    }

    public async Task<CustomerPaymentDto> RecordCustomerPaymentAsync(
        RecordCustomerPaymentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");

        var tenantId = RequireTenantId();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found.");

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var branch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Branch {request.BranchId} not found.");

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var count = await _context.CustomerPayments.CountAsync(p => p.TenantId == tenantId, cancellationToken);
            var paymentNumber = $"PAY-{branch.BranchCode ?? "BR"}-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

            var payment = new CustomerPayment
            {
                TenantId = tenantId,
                PaymentNumber = paymentNumber,
                CustomerId = request.CustomerId,
                CompanyId = request.CompanyId,
                BranchId = request.BranchId,
                PaymentDate = request.PaymentDate ?? DateTime.UtcNow,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Notes = request.Notes?.Trim(),
                Status = CustomerPaymentStatus.Active,
                ReceivedByUserId = userId
            };

            decimal totalAllocated = 0m;

            if (request.Allocations != null && request.Allocations.Any())
            {
                // Explicit allocations provided
                foreach (var allocReq in request.Allocations.Where(a => a.AllocatedAmount > 0))
                {
                    if (totalAllocated + allocReq.AllocatedAmount > request.Amount)
                        throw new InvalidOperationException("Sum of allocated amounts exceeds total payment amount.");

                    var sale = await _context.Sales
                        .Include(s => s.Branch)
                        .FirstOrDefaultAsync(s => s.Id == allocReq.SaleId && s.TenantId == tenantId, cancellationToken)
                        ?? throw new KeyNotFoundException($"Invoice {allocReq.SaleId} not found.");

                    if (sale.CustomerId != request.CustomerId)
                        throw new InvalidOperationException($"Invoice {sale.InvoiceNumber} does not belong to customer {customer.Name}.");

                    var invoiceCompanyId = sale.CompanyId ?? sale.Branch?.CompanyId ?? Guid.Empty;
                    if (invoiceCompanyId != request.CompanyId)
                    {
                        throw new InvalidOperationException(
                            $"Company AR Isolation: Cannot allocate payment for {company.TradeName ?? company.LegalName} to invoice {sale.InvoiceNumber} belonging to another company.");
                    }

                    if (allocReq.AllocatedAmount > sale.BalanceDue)
                    {
                        throw new InvalidOperationException(
                            $"Allocation amount (₹{allocReq.AllocatedAmount:N2}) exceeds invoice {sale.InvoiceNumber} balance due (₹{sale.BalanceDue:N2}).");
                    }

                    sale.BalanceDue -= allocReq.AllocatedAmount;
                    totalAllocated += allocReq.AllocatedAmount;

                    payment.Allocations.Add(new PaymentAllocation
                    {
                        TenantId = tenantId,
                        CustomerPayment = payment,
                        SaleId = sale.Id,
                        AllocatedAmount = allocReq.AllocatedAmount,
                        AllocationDate = payment.PaymentDate,
                        IsReversed = false
                    });
                }
            }
            else
            {
                // Auto-allocate FIFO across unpaid invoices belonging to this company
                var openSales = await _context.Sales
                    .Include(s => s.Branch)
                    .Where(s => s.CustomerId == request.CustomerId &&
                                s.TenantId == tenantId &&
                                s.Status == SaleStatus.Completed &&
                                s.BalanceDue > 0 &&
                                (s.CompanyId == request.CompanyId || (s.Branch != null && s.Branch.CompanyId == request.CompanyId)))
                    .OrderBy(s => s.InvoiceDate)
                    .ToListAsync(cancellationToken);

                var remainingToAllocate = request.Amount;
                foreach (var sale in openSales)
                {
                    if (remainingToAllocate <= 0) break;

                    var allocAmount = Math.Min(remainingToAllocate, sale.BalanceDue);
                    sale.BalanceDue -= allocAmount;
                    remainingToAllocate -= allocAmount;
                    totalAllocated += allocAmount;

                    payment.Allocations.Add(new PaymentAllocation
                    {
                        TenantId = tenantId,
                        CustomerPayment = payment,
                        SaleId = sale.Id,
                        AllocatedAmount = allocAmount,
                        AllocationDate = payment.PaymentDate,
                        IsReversed = false
                    });
                }
            }

            payment.AllocatedAmount = totalAllocated;
            payment.UnallocatedAmount = request.Amount - totalAllocated;

            // Reduce customer balance
            customer.OutstandingBalance -= request.Amount;

            // Record append-only ledger entry
            var ledgerEntry = new CustomerReceivableLedger
            {
                TenantId = tenantId,
                CustomerId = request.CustomerId,
                CompanyId = request.CompanyId,
                BranchId = request.BranchId,
                CustomerPayment = payment,
                EntryType = ReceivableEntryType.PaymentCredit,
                EntryDate = payment.PaymentDate,
                ReferenceNumber = payment.PaymentNumber,
                DebitAmount = 0m,
                CreditAmount = request.Amount,
                RunningBalance = customer.OutstandingBalance,
                Description = $"Payment received via {request.PaymentMethod}: {payment.PaymentNumber} (Allocated: ₹{totalAllocated:N2}, Advance: ₹{payment.UnallocatedAmount:N2})",
                CreatedByUserId = userId
            };

            await _context.CustomerPayments.AddAsync(payment, cancellationToken);
            await _context.CustomerReceivableLedgers.AddAsync(ledgerEntry, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetCustomerPaymentByIdAsync(payment.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CustomerPaymentDto> ReverseCustomerPaymentAsync(
        Guid paymentId,
        ReverseCustomerPaymentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var payment = await _context.CustomerPayments
            .Include(p => p.Customer)
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.Allocations)
            .ThenInclude(a => a.Sale)
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Payment {paymentId} not found.");

        if (payment.Status == CustomerPaymentStatus.Reversed)
            throw new InvalidOperationException($"Payment {payment.PaymentNumber} is already reversed.");

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            payment.Status = CustomerPaymentStatus.Reversed;
            payment.ReversedAt = DateTime.UtcNow;
            payment.ReversedByUserId = userId;
            payment.ReversalReason = string.IsNullOrWhiteSpace(request.Reason) ? "Payment reversed" : request.Reason.Trim();

            // Reverse all allocations and restore invoice balance dues
            foreach (var alloc in payment.Allocations.Where(a => !a.IsReversed))
            {
                alloc.IsReversed = true;
                alloc.ReversedAt = DateTime.UtcNow;

                if (alloc.Sale != null)
                {
                    alloc.Sale.BalanceDue += alloc.AllocatedAmount;
                }
            }

            // Restore customer balance
            if (payment.Customer != null)
            {
                payment.Customer.OutstandingBalance += payment.Amount;
            }

            // Record append-only ledger reversal entry
            var ledgerEntry = new CustomerReceivableLedger
            {
                TenantId = tenantId,
                CustomerId = payment.CustomerId,
                CompanyId = payment.CompanyId,
                BranchId = payment.BranchId,
                CustomerPaymentId = payment.Id,
                EntryType = ReceivableEntryType.PaymentReversalDebit,
                EntryDate = DateTime.UtcNow,
                ReferenceNumber = payment.PaymentNumber,
                DebitAmount = payment.Amount,
                CreditAmount = 0m,
                RunningBalance = payment.Customer?.OutstandingBalance ?? 0m,
                Description = $"Reversal of payment {payment.PaymentNumber}: {payment.ReversalReason}",
                CreatedByUserId = userId
            };

            await _context.CustomerReceivableLedgers.AddAsync(ledgerEntry, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetCustomerPaymentByIdAsync(payment.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CustomerPaymentDto> GetCustomerPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var p = await _context.CustomerPayments
            .Include(p => p.Customer)
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.ReversedByUser)
            .Include(p => p.Allocations)
            .ThenInclude(a => a.Sale)
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer payment {paymentId} not found.");

        return MapPaymentDto(p);
    }

    public async Task<List<CustomerPaymentDto>> GetCustomerPaymentsAsync(
        Guid? customerId = null,
        Guid? companyId = null,
        Guid? branchId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerPaymentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.CustomerPayments
            .Include(p => p.Customer)
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.ReversedByUser)
            .Include(p => p.Allocations)
            .ThenInclude(a => a.Sale)
            .Where(p => p.TenantId == tenantId);

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(p => p.CustomerId == customerId.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(p => p.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(p => p.BranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(p => p.PaymentDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(p => p.PaymentDate <= toDate.Value);

        var list = await query
            .OrderByDescending(p => p.PaymentDate)
            .Take(100)
            .ToListAsync(cancellationToken);

        return list.Select(MapPaymentDto).ToList();
    }

    public async Task<CustomerStatementDto> GetCustomerStatementAsync(
        Guid customerId,
        Guid? companyId,
        DateTime? startDate,
        DateTime? endDate,
        Guid? branchId = null,
        bool isLifetime = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        Branch? branch = null;
        Company? company = null;

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            branch = await _context.Branches
                .Include(b => b.Company)
                .FirstOrDefaultAsync(b => b.Id == branchId.Value && b.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Branch {branchId} not found.");
            company = branch.Company;
        }
        else if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Id == companyId.Value && c.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Company {companyId} not found.");
        }
        else
        {
            company = await _context.Companies
                .Where(c => c.TenantId == tenantId)
                .OrderBy(c => c.LegalName)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var baseQuery = _context.CustomerReceivableLedgers
            .Include(l => l.Sale)
            .Include(l => l.CustomerPayment)
            .Include(l => l.Branch)
            .Include(l => l.Company)
            .Where(l => l.CustomerId == customerId && l.TenantId == tenantId);

        if (branch != null)
        {
            baseQuery = baseQuery.Where(l => l.BranchId == branch.Id);
        }
        else if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(l => l.CompanyId == companyId.Value);
        }

        decimal openingBalance = 0m;
        List<CustomerReceivableLedger> periodEntries;
        DateTime effectiveStart;
        DateTime effectiveEnd = endDate ?? DateTime.UtcNow;

        if (isLifetime || !startDate.HasValue)
        {
            periodEntries = await baseQuery
                .OrderBy(l => l.EntryDate)
                .ThenBy(l => l.CreatedAt)
                .ToListAsync(cancellationToken);

            effectiveStart = periodEntries.Any()
                ? periodEntries.Min(e => e.Sale?.InvoiceDate ?? e.EntryDate)
                : DateTime.UtcNow;
            effectiveEnd = periodEntries.Any()
                ? periodEntries.Max(e => e.Sale?.InvoiceDate ?? e.EntryDate)
                : DateTime.UtcNow;
        }
        else
        {
            effectiveStart = startDate.Value;
            var priorEntries = await baseQuery
                .Where(l => l.EntryDate < effectiveStart)
                .ToListAsync(cancellationToken);
            openingBalance = priorEntries.Sum(l => l.DebitAmount - l.CreditAmount);

            periodEntries = await baseQuery
                .Where(l => l.EntryDate >= effectiveStart && l.EntryDate <= effectiveEnd)
                .OrderBy(l => l.EntryDate)
                .ThenBy(l => l.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        var statementLines = new List<CustomerStatementLineDto>();
        var currentRunningBalance = openingBalance;

        foreach (var entry in periodEntries)
        {
            currentRunningBalance += (entry.DebitAmount - entry.CreditAmount);
            var effectiveDate = entry.Sale?.InvoiceDate ?? entry.EntryDate;
            var paymentMethodName = entry.CustomerPayment != null
                ? entry.CustomerPayment.PaymentMethod.ToString()
                : (entry.Sale != null ? entry.Sale.PrimaryPaymentMethod.ToString() : null);

            statementLines.Add(new CustomerStatementLineDto
            {
                Date = effectiveDate,
                InvoiceDate = entry.Sale?.InvoiceDate,
                ReferenceNumber = entry.ReferenceNumber,
                TransactionType = FormatEntryTypeName(entry.EntryType),
                PaymentMethodName = paymentMethodName,
                BranchName = entry.Branch?.Name,
                CompanyName = entry.Company?.TradeName ?? entry.Company?.LegalName,
                Description = entry.Description,
                Debit = entry.DebitAmount,
                Credit = entry.CreditAmount,
                RunningBalance = currentRunningBalance
            });
        }

        var totalDebits = periodEntries.Sum(e => e.DebitAmount);
        var totalCredits = periodEntries.Sum(e => e.CreditAmount);
        var closingBalance = openingBalance + totalDebits - totalCredits;

        var outstandingInvoices = await GetCustomerOutstandingInvoicesAsync(
            customerId,
            branch != null ? null : (companyId.HasValue && companyId.Value != Guid.Empty ? companyId : null),
            branch?.Id,
            cancellationToken);

        var companyAddress = company != null
            ? string.Join(", ", new[] { company.AddressLine1, company.AddressLine2, company.City, company.State, company.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : string.Empty;

        var branchAddress = branch != null
            ? string.Join(", ", new[] { branch.AddressLine1, branch.City, branch.State, branch.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : null;

        return new CustomerStatementDto
        {
            CustomerId = customer.Id,
            CustomerCode = customer.Code,
            CustomerName = customer.Name,
            CustomerPhone = customer.Phone,
            CustomerAddress = customer.Address,
            CustomerGstin = customer.GSTIN,
            CompanyId = company?.Id,
            CompanyName = company != null ? (company.TradeName ?? company.LegalName) : "All Branches & Companies",
            CompanyGstin = company?.GSTIN,
            CompanyAddress = companyAddress,
            CompanyPhone = company?.Phone,
            CompanyEmail = company?.Email,
            BranchId = branch?.Id,
            BranchName = branch?.Name,
            BranchCode = branch?.BranchCode,
            BranchAddress = branchAddress,
            BranchPhone = branch?.Phone,
            IsLifetime = isLifetime || !startDate.HasValue,
            StartDate = effectiveStart,
            EndDate = effectiveEnd,
            OpeningBalance = openingBalance,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            ClosingBalance = closingBalance,
            Entries = statementLines,
            OutstandingInvoices = outstandingInvoices
        };
    }

    public async Task<ReceivablesAgingReportDto> GetReceivablesAgingReportAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        DateTime? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var refDate = asOfDate ?? DateTime.UtcNow;

        var query = _context.Sales
            .Include(s => s.Customer)
            .Include(s => s.Company)
            .Include(s => s.Branch)
            .ThenInclude(b => b!.Company)
            .Where(s => s.TenantId == tenantId && s.Status == SaleStatus.Completed && s.BalanceDue > 0);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(s => s.CompanyId == companyId.Value || (s.Branch != null && s.Branch.CompanyId == companyId.Value));

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == branchId.Value);

        var openSales = await query.ToListAsync(cancellationToken);

        // Group by Customer and Company
        var grouped = openSales
            .GroupBy(s => new
            {
                CustomerId = s.CustomerId ?? Guid.Empty,
                CompanyId = s.CompanyId ?? s.Branch?.CompanyId ?? Guid.Empty
            })
            .ToList();

        var rows = new List<CustomerAgingRowDto>();
        decimal grandTotal = 0m;
        decimal grandCurrent = 0m;
        decimal grand31To60 = 0m;
        decimal grand61To90 = 0m;
        decimal grandOver90 = 0m;

        foreach (var group in grouped)
        {
            var firstSale = group.First();
            var customer = firstSale.Customer;
            var company = firstSale.Company ?? firstSale.Branch?.Company;

            decimal custCurrent = 0m;
            decimal cust31To60 = 0m;
            decimal cust61To90 = 0m;
            decimal custOver90 = 0m;
            DateTime? oldest = null;

            foreach (var sale in group)
            {
                if (!oldest.HasValue || sale.InvoiceDate < oldest.Value)
                    oldest = sale.InvoiceDate;

                var ageDays = (refDate.Date - sale.InvoiceDate.Date).TotalDays;
                if (ageDays <= 30)
                    custCurrent += sale.BalanceDue;
                else if (ageDays <= 60)
                    cust31To60 += sale.BalanceDue;
                else if (ageDays <= 90)
                    cust61To90 += sale.BalanceDue;
                else
                    custOver90 += sale.BalanceDue;
            }

            var totalRow = custCurrent + cust31To60 + cust61To90 + custOver90;
            grandTotal += totalRow;
            grandCurrent += custCurrent;
            grand31To60 += cust31To60;
            grand61To90 += cust61To90;
            grandOver90 += custOver90;

            rows.Add(new CustomerAgingRowDto
            {
                CustomerId = group.Key.CustomerId,
                CustomerCode = customer?.Code ?? string.Empty,
                CustomerName = customer?.Name ?? firstSale.CustomerName,
                CustomerPhone = customer?.Phone ?? firstSale.CustomerPhone ?? string.Empty,
                CompanyId = group.Key.CompanyId,
                CompanyName = company?.TradeName ?? company?.LegalName ?? string.Empty,
                TotalOutstanding = totalRow,
                CurrentBucket = custCurrent,
                Bucket31To60 = cust31To60,
                Bucket61To90 = cust61To90,
                BucketOver90 = custOver90,
                OldestInvoiceDate = oldest,
                CreditLimit = customer?.CreditLimit ?? 0m,
                CreditDays = customer?.CreditDays ?? 30
            });
        }

        return new ReceivablesAgingReportDto
        {
            AsOfDate = refDate,
            TotalReceivable = grandTotal,
            CurrentBucket = grandCurrent,
            Bucket31To60 = grand31To60,
            Bucket61To90 = grand61To90,
            BucketOver90 = grandOver90,
            CustomerRows = rows.OrderByDescending(r => r.TotalOutstanding).ToList()
        };
    }

    public async Task<AccountsReceivableDashboardDto> GetArDashboardAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var now = DateTime.UtcNow;

        var salesQuery = _context.Sales
            .Include(s => s.Branch)
            .Where(s => s.TenantId == tenantId && s.Status == SaleStatus.Completed && s.BalanceDue > 0);

        var paymentsQuery = _context.CustomerPayments
            .Where(p => p.TenantId == tenantId && p.Status == CustomerPaymentStatus.Active);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            salesQuery = salesQuery.Where(s => s.CompanyId == companyId.Value || (s.Branch != null && s.Branch.CompanyId == companyId.Value));
            paymentsQuery = paymentsQuery.Where(p => p.CompanyId == companyId.Value);
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);
            paymentsQuery = paymentsQuery.Where(p => p.BranchId == branchId.Value);
        }

        var openSales = await salesQuery.ToListAsync(cancellationToken);
        var activePayments = await paymentsQuery.ToListAsync(cancellationToken);

        var totalReceivables = openSales.Sum(s => s.BalanceDue);
        var totalOverdue = openSales.Where(s => s.DueDate.HasValue && s.DueDate.Value < now).Sum(s => s.BalanceDue);
        var totalUnallocated = activePayments.Sum(p => p.UnallocatedAmount);

        // Customers count
        var customers = await _context.Customers
            .Where(c => c.TenantId == tenantId && c.IsActive && !c.IsWalkIn)
            .ToListAsync(cancellationToken);

        var overLimitCount = customers.Count(c => c.CreditLimit > 0 && c.OutstandingBalance > c.CreditLimit);
        var overdueCustomerIds = openSales.Where(s => s.DueDate.HasValue && s.DueDate.Value < now && s.CustomerId.HasValue).Select(s => s.CustomerId!.Value).Distinct().ToHashSet();

        // Company summaries
        var companies = await _context.Companies.Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);
        var companySummaries = new List<CompanyArSummaryDto>();

        var firstDayOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var comp in companies)
        {
            var compOpenSales = openSales.Where(s => s.CompanyId == comp.Id || (s.Branch != null && s.Branch.CompanyId == comp.Id)).ToList();
            var compPayments = activePayments.Where(p => p.CompanyId == comp.Id).ToList();

            var collectedThisMonth = compPayments
                .Where(p => p.PaymentDate >= firstDayOfMonth)
                .Sum(p => p.Amount);

            companySummaries.Add(new CompanyArSummaryDto
            {
                CompanyId = comp.Id,
                CompanyName = comp.TradeName ?? comp.LegalName,
                CompanyGstin = comp.GSTIN,
                TotalReceivable = compOpenSales.Sum(s => s.BalanceDue),
                TotalOverdue = compOpenSales.Where(s => s.DueDate.HasValue && s.DueDate.Value < now).Sum(s => s.BalanceDue),
                CurrentMonthCollected = collectedThisMonth,
                UnallocatedAdvances = compPayments.Sum(p => p.UnallocatedAmount)
            });
        }

        // Top Debtors
        var topDebtorCustomers = customers
            .Where(c => c.OutstandingBalance > 0)
            .OrderByDescending(c => c.OutstandingBalance)
            .Take(5)
            .ToList();

        var topDebtors = new List<CustomerReceivableSummaryDto>();
        foreach (var c in topDebtorCustomers)
        {
            topDebtors.Add(await GetCustomerArSummaryAsync(c.Id, cancellationToken));
        }

        // Recent Payments
        var recentPayments = await _context.CustomerPayments
            .Include(p => p.Customer)
            .Include(p => p.Company)
            .Include(p => p.Branch)
            .Include(p => p.ReceivedByUser)
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.PaymentDate)
            .Take(10)
            .ToListAsync(cancellationToken);

        return new AccountsReceivableDashboardDto
        {
            TotalReceivables = totalReceivables,
            TotalOverdue = totalOverdue,
            TotalUnallocatedAdvances = totalUnallocated,
            TotalCreditCustomers = customers.Count(c => c.OutstandingBalance > 0 || c.CreditLimit > 0),
            OverLimitCustomersCount = overLimitCount,
            OverdueCustomersCount = overdueCustomerIds.Count,
            CompanySummaries = companySummaries,
            TopDebtors = topDebtors,
            RecentPayments = recentPayments.Select(MapPaymentDto).ToList()
        };
    }

    public async Task<CustomerDto> UpdateCustomerCreditConfigAsync(
        Guid customerId,
        UpdateCustomerCreditConfigRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        customer.CreditLimit = request.CreditLimit;
        customer.CreditDays = request.CreditDays > 0 ? request.CreditDays : 30;
        customer.IsCreditBlocked = request.IsCreditBlocked;

        await _context.SaveChangesAsync(cancellationToken);

        var creditStatus = CustomerCreditStatus.GoodStanding;
        if (customer.IsCreditBlocked)
            creditStatus = CustomerCreditStatus.Blocked;
        else if (customer.CreditLimit > 0 && customer.OutstandingBalance > customer.CreditLimit)
            creditStatus = CustomerCreditStatus.OverLimit;
        else if (customer.CreditLimit > 0 && customer.OutstandingBalance >= customer.CreditLimit * 0.9m)
            creditStatus = CustomerCreditStatus.NearLimit;

        return new CustomerDto
        {
            Id = customer.Id,
            Code = customer.Code,
            Name = customer.Name,
            Phone = customer.Phone,
            Email = customer.Email,
            GSTIN = customer.GSTIN,
            Address = customer.Address,
            City = customer.City,
            State = customer.State,
            Pincode = customer.Pincode,
            CreditLimit = customer.CreditLimit,
            OutstandingBalance = customer.OutstandingBalance,
            CreditDays = customer.CreditDays,
            IsCreditBlocked = customer.IsCreditBlocked,
            CreditStatus = creditStatus,
            CreditStatusName = FormatCreditStatusName(creditStatus),
            IsWalkIn = customer.IsWalkIn,
            IsActive = customer.IsActive
        };
    }

    private static CustomerPaymentDto MapPaymentDto(CustomerPayment p)
    {
        return new CustomerPaymentDto
        {
            Id = p.Id,
            PaymentNumber = p.PaymentNumber,
            CustomerId = p.CustomerId,
            CustomerName = p.Customer?.Name ?? string.Empty,
            CustomerPhone = p.Customer?.Phone,
            CompanyId = p.CompanyId,
            CompanyName = p.Company?.TradeName ?? p.Company?.LegalName ?? string.Empty,
            CompanyGstin = p.Company?.GSTIN,
            BranchId = p.BranchId,
            BranchName = p.Branch?.Name ?? string.Empty,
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
            ReceivedByUserId = p.ReceivedByUserId,
            ReceivedByUserName = p.ReceivedByUser?.FullName ?? p.ReceivedByUser?.Username,
            ReversedAt = p.ReversedAt,
            ReversedByUserId = p.ReversedByUserId,
            ReversedByUserName = p.ReversedByUser?.FullName ?? p.ReversedByUser?.Username,
            ReversalReason = p.ReversalReason,
            Allocations = p.Allocations.Select(a => new PaymentAllocationDto
            {
                Id = a.Id,
                CustomerPaymentId = a.CustomerPaymentId,
                PaymentNumber = p.PaymentNumber,
                SaleId = a.SaleId,
                InvoiceNumber = a.Sale?.InvoiceNumber ?? string.Empty,
                InvoiceDate = a.Sale?.InvoiceDate ?? DateTime.UtcNow,
                InvoiceTotal = a.Sale?.GrandTotal ?? 0m,
                AllocatedAmount = a.AllocatedAmount,
                AllocationDate = a.AllocationDate,
                IsReversed = a.IsReversed,
                ReversedAt = a.ReversedAt
            }).ToList()
        };
    }

    private static string FormatCreditStatusName(CustomerCreditStatus status) => status switch
    {
        CustomerCreditStatus.GoodStanding => "Good Standing",
        CustomerCreditStatus.NearLimit => "Near Limit (90%+)",
        CustomerCreditStatus.OverLimit => "Credit Limit Exceeded",
        CustomerCreditStatus.Blocked => "Credit Blocked",
        _ => status.ToString()
    };

    private static string FormatEntryTypeName(ReceivableEntryType type) => type switch
    {
        ReceivableEntryType.InvoiceDebit => "Invoice Debit",
        ReceivableEntryType.PaymentCredit => "Payment Receipt",
        ReceivableEntryType.ReturnCredit => "Sales Return Credit",
        ReceivableEntryType.AdjustmentDebit => "Debit Adjustment",
        ReceivableEntryType.AdjustmentCredit => "Credit Adjustment",
        ReceivableEntryType.PaymentReversalDebit => "Payment Reversal Debit",
        _ => type.ToString()
    };
}
