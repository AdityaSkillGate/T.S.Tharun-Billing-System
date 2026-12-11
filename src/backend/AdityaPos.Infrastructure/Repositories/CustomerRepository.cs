using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Repositories;

/// <summary>
/// Customer repository implementation for Khata and customer profile lookups.
/// </summary>
public class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext context) : base(context)
    {
    }

    public Task<List<Customer>> SearchCustomersAsync(string? search, CancellationToken cancellationToken = default)
        => SearchCustomersAsync(search, null, cancellationToken);

    public async Task<List<Customer>> SearchCustomersAsync(string? search, Guid? companyId, CancellationToken cancellationToken = default)
    {
        var query = _context.Customers
            .AsNoTracking()
            .Where(c => c.IsActive);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(c => c.CompanyId == null || c.CompanyId == companyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(s) ||
                (x.LegalName != null && x.LegalName.ToLower().Contains(s)) ||
                (x.TradeName != null && x.TradeName.ToLower().Contains(s)) ||
                x.Phone.Contains(s) ||
                x.Code.ToLower().Contains(s) ||
                (x.GSTIN != null && x.GSTIN.ToLower().Contains(s)));
        }

        return await query.OrderBy(c => c.Name).Take(100).ToListAsync(cancellationToken);
    }

    public async Task<Customer?> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Customer?> GetCustomerByPhoneAsync(string phone, CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Phone == phone && c.IsActive, cancellationToken);
    }

    public async Task UpdateOutstandingBalanceAsync(Guid customerId, decimal delta, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
        if (customer != null)
        {
            customer.OutstandingBalance += delta;
            customer.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
