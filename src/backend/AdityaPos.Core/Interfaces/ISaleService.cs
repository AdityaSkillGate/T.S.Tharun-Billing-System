using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface ISaleService
{
    // Sales Operations
    Task<SaleDto> CheckoutSaleAsync(CheckoutSaleRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<SaleDto> CreateSaleAsync(CheckoutSaleRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<SaleDto> UpdateSaleAsync(Guid saleId, CheckoutSaleRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<SaleDto> HoldSaleAsync(CheckoutSaleRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<SaleDto>> GetHeldSalesAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task<bool> DeleteHeldSaleAsync(Guid saleId, CancellationToken cancellationToken = default);
    Task<SaleDto> GetSaleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SaleDto> GetSaleByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default);
    Task<List<SaleDto>> GetSalesHistoryAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentType? docType,
        SaleStatus? status,
        string? search,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);
    Task<SaleDto> CancelSaleAsync(Guid saleId, string reason, Guid userId, CancellationToken cancellationToken = default);
    Task<SaleDto> CreateSalesReturnAsync(CreateSalesReturnRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<SalesReturnDto> ProcessReturnOrExchangeAsync(CreateSalesReturnRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<SalesReturnDto>> GetSalesReturnsAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        SalesReturnSettlementType? settlementType,
        string? search,
        Guid? userId = null,
        CancellationToken cancellationToken = default);
    Task<SalesReturnDto> GetSalesReturnByIdAsync(Guid id, Guid? userId = null, CancellationToken cancellationToken = default);

    // Customer Operations
    Task<List<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default);
    Task<CustomerDto> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
}
