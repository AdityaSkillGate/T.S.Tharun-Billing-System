using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

/// <summary>
/// Service interface for Customer profile and Khata business operations.
/// </summary>
public interface ICustomerService
{
    Task<List<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default);
    Task<List<CustomerDto>> GetCustomersAsync(string? search, Guid? companyId, CancellationToken cancellationToken = default);
    Task<CustomerDto> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerDto> UpdateCustomerAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
}
