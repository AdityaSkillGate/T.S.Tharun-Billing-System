using AdityaPos.Core.Entities.Sales;

namespace AdityaPos.Core.Interfaces.Repositories;

/// <summary>
/// Repository interface for Customer management and Khata ledger operations.
/// </summary>
public interface ICustomerRepository : IRepository<Customer>
{
    Task<List<Customer>> SearchCustomersAsync(string? search, CancellationToken cancellationToken = default);
    Task<List<Customer>> SearchCustomersAsync(string? search, Guid? companyId, CancellationToken cancellationToken = default);

    Task<Customer?> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Customer?> GetCustomerByPhoneAsync(string phone, CancellationToken cancellationToken = default);

    Task UpdateOutstandingBalanceAsync(Guid customerId, decimal delta, CancellationToken cancellationToken = default);
}
