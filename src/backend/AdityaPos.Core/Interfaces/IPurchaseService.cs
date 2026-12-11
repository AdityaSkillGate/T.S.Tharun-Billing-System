using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IPurchaseService
{
    // Suppliers
    Task<List<SupplierDto>> GetSuppliersAsync(string? search, bool activeOnly, CancellationToken cancellationToken = default);
    Task<SupplierDto> GetSupplierByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateSupplierAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<SupplierDto> UpdateSupplierAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<SupplierPaymentDto> RecordSupplierPaymentAsync(RecordSupplierPaymentRequest request, CancellationToken cancellationToken = default);
    Task<List<SupplierPaymentDto>> GetSupplierPaymentsAsync(Guid? supplierId, CancellationToken cancellationToken = default);

    // Purchase Orders
    Task<List<PurchaseOrderDto>> GetPurchaseOrdersAsync(Guid? branchId, PurchaseOrderStatus? status, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> GetPurchaseOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid id, CancellationToken cancellationToken = default);

    // Purchase Receipts
    Task<List<PurchaseReceiptDto>> GetPurchaseReceiptsAsync(Guid? branchId, CancellationToken cancellationToken = default);
    Task<PurchaseReceiptDto> GetPurchaseReceiptByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseReceiptDto> CreatePurchaseReceiptAsync(CreatePurchaseReceiptRequest request, Guid? userId, CancellationToken cancellationToken = default);

    // Supplier Returns
    Task<List<SupplierReturnDto>> GetSupplierReturnsAsync(Guid? branchId, CancellationToken cancellationToken = default);
    Task<SupplierReturnDto> CreateSupplierReturnAsync(CreateSupplierReturnRequest request, Guid? userId, CancellationToken cancellationToken = default);
}
