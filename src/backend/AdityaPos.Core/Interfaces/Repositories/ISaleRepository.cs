using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces.Repositories;

/// <summary>
/// Repository interface for Sales, Billing, and Invoice operations.
/// </summary>
public interface ISaleRepository : IRepository<Sale>
{
    Task<Sale?> GetSaleWithDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Sale?> GetSaleWithDetailsByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default);

    Task<List<Sale>> GetHeldSalesByBranchAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task<List<Sale>> GetSalesHistoryAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentType? docType,
        SaleStatus? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<string> GenerateInvoiceNumberAsync(Guid branchId, DocumentType docType, CancellationToken cancellationToken = default);

    Task<SalesReturn?> GetSalesReturnByIdAsync(Guid returnId, CancellationToken cancellationToken = default);

    Task AddSalesReturnAsync(SalesReturn salesReturn, CancellationToken cancellationToken = default);
}
