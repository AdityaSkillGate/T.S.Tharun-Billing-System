using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Repositories;

/// <summary>
/// Sales and billing repository implementation.
/// </summary>
public class SaleRepository : Repository<Sale>, ISaleRepository
{
    public SaleRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Sale?> GetSaleWithDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Sale?> GetSaleWithDetailsByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default)
    {
        return await _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.InvoiceNumber.ToLower() == invoiceNumber.Trim().ToLower(), cancellationToken);
    }

    public async Task<List<Sale>> GetHeldSalesByBranchAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        return await _context.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.BranchId == branchId && s.Status == SaleStatus.Held)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Sale>> GetSalesHistoryAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentType? docType,
        SaleStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Where(s => s.Status != SaleStatus.Held);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(s => s.InvoiceDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(s => s.InvoiceDate <= toDate.Value);

        if (docType.HasValue)
            query = query.Where(s => s.DocumentType == docType.Value);

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.InvoiceNumber.ToLower().Contains(s) ||
                x.CustomerName.ToLower().Contains(s) ||
                (x.CustomerPhone != null && x.CustomerPhone.Contains(s)));
        }

        return await query
            .OrderByDescending(s => s.InvoiceDate)
            .Take(150)
            .ToListAsync(cancellationToken);
    }

    public async Task<string> GenerateInvoiceNumberAsync(Guid branchId, DocumentType docType, CancellationToken cancellationToken = default)
    {
        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);
        var tenantId = branch?.TenantId ?? Guid.Empty;

        var currentYear = DateTime.UtcNow.Year;
        var nextYear = (currentYear + 1) % 100;
        var financialYear = $"{currentYear}-{nextYear:D2}";

        var sequence = await _context.InvoiceSequences
            .FirstOrDefaultAsync(s => s.TenantId == tenantId &&
                                      s.BranchId == branchId &&
                                      s.DocumentType == docType &&
                                      s.FinancialYear == financialYear,
                                 cancellationToken);

        if (sequence == null)
        {
            var prefix = docType == DocumentType.GstTaxInvoice ? "INV" : "MEMO";
            sequence = new InvoiceSequence
            {
                TenantId = tenantId,
                BranchId = branchId,
                DocumentType = docType,
                Prefix = prefix,
                FinancialYear = financialYear,
                CurrentNumber = 1
            };
            await _context.InvoiceSequences.AddAsync(sequence, cancellationToken);
        }
        else
        {
            sequence.CurrentNumber += 1;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return $"{sequence.Prefix}/{sequence.FinancialYear}/{sequence.CurrentNumber:D4}";
    }

    public async Task<SalesReturn?> GetSalesReturnByIdAsync(Guid returnId, CancellationToken cancellationToken = default)
    {
        return await _context.SalesReturns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == returnId, cancellationToken);
    }

    public async Task AddSalesReturnAsync(SalesReturn salesReturn, CancellationToken cancellationToken = default)
    {
        await _context.SalesReturns.AddAsync(salesReturn, cancellationToken);
    }
}
