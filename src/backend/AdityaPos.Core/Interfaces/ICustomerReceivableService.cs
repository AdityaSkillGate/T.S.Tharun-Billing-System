using AdityaPos.Core.DTOs;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface ICustomerReceivableService
{
    Task<CustomerReceivableSummaryDto> GetCustomerArSummaryAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<List<CustomerReceivableLedgerEntryDto>> GetCustomerLedgerAsync(Guid customerId, DateTime? fromDate = null, DateTime? toDate = null, Guid? companyId = null, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<List<CustomerOutstandingInvoiceDto>> GetCustomerOutstandingInvoicesAsync(Guid customerId, Guid? companyId = null, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> RecordCustomerPaymentAsync(RecordCustomerPaymentRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> ReverseCustomerPaymentAsync(Guid paymentId, ReverseCustomerPaymentRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> GetCustomerPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<List<CustomerPaymentDto>> GetCustomerPaymentsAsync(Guid? customerId = null, Guid? companyId = null, Guid? branchId = null, DateTime? fromDate = null, DateTime? toDate = null, CustomerPaymentStatus? status = null, CancellationToken cancellationToken = default);
    Task<CustomerStatementDto> GetCustomerStatementAsync(Guid customerId, Guid? companyId, DateTime? startDate, DateTime? endDate, Guid? branchId = null, bool isLifetime = false, CancellationToken cancellationToken = default);
    Task<ReceivablesAgingReportDto> GetReceivablesAgingReportAsync(Guid? companyId = null, Guid? branchId = null, DateTime? asOfDate = null, CancellationToken cancellationToken = default);
    Task<AccountsReceivableDashboardDto> GetArDashboardAsync(Guid? companyId = null, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<CustomerDto> UpdateCustomerCreditConfigAsync(Guid customerId, UpdateCustomerCreditConfigRequest request, CancellationToken cancellationToken = default);
}
