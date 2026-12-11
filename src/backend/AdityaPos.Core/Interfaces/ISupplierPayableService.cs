using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface ISupplierPayableService
{
    // Dashboard & Summaries
    Task<SupplierApDashboardDto> GetApDashboardAsync(CancellationToken cancellationToken = default);
    Task<List<SupplierPayableSummaryDto>> GetSupplierSummariesAsync(string? search, Guid? companyId, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<SupplierPayableSummaryDto> GetSupplierApSummaryByIdAsync(Guid supplierId, Guid? companyId = null, CancellationToken cancellationToken = default);

    // Invoices
    Task<List<SupplierInvoiceDto>> GetInvoicesAsync(Guid? supplierId, Guid? companyId, Guid? branchId, SupplierInvoiceStatus? status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<SupplierInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<SupplierInvoiceDto>> GetOutstandingInvoicesAsync(Guid supplierId, Guid companyId, CancellationToken cancellationToken = default);
    Task<SupplierInvoiceDto> PostSupplierInvoiceAsync(CreateSupplierInvoiceRequest request, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<SupplierInvoiceDto> PostSupplierInvoiceFromReceiptAsync(Guid purchaseReceiptId, string? supplierInvoiceNumber = null, DateTime? dueDate = null, Guid? userId = null, CancellationToken cancellationToken = default);

    // Payments & Allocations
    Task<SupplierPaymentDto> RecordPaymentVoucherAsync(RecordSupplierPaymentVoucherRequest request, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<List<SupplierPaymentDto>> GetPaymentsAsync(Guid? supplierId, Guid? companyId, Guid? branchId, SupplierPaymentStatus? status, CancellationToken cancellationToken = default);
    Task<SupplierPaymentDto> GetPaymentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SupplierPaymentDto> ReversePaymentAsync(Guid paymentId, ReverseSupplierPaymentRequest request, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<SupplierPaymentAllocationDto> AllocateAdvanceAsync(AllocateSupplierAdvanceRequest request, Guid? userId = null, CancellationToken cancellationToken = default);

    // Ledger & Statements
    Task<List<SupplierPayableLedgerDto>> GetPayableLedgerAsync(Guid supplierId, Guid companyId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<SupplierStatementDto> GetSupplierStatementAsync(SupplierStatementRequest request, CancellationToken cancellationToken = default);

    // Aging Report
    Task<SupplierAgingReportDto> GetAgingReportAsync(Guid? companyId, DateTime? asOfDate = null, CancellationToken cancellationToken = default);

    // Purchase Returns / Credit Notes
    Task<SupplierPayableLedgerDto?> PostPurchaseReturnCreditNoteAsync(Guid supplierReturnId, Guid? userId = null, CancellationToken cancellationToken = default);
}
