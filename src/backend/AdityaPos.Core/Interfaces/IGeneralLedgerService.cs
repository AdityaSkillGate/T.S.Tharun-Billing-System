using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IGeneralLedgerService
{
    // Chart of Accounts
    Task<ChartOfAccountsSummaryDto> GetChartOfAccountsAsync(Guid companyId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<AccountDto> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<AccountDto> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);
    Task<AccountDto> UpdateAccountAsync(Guid accountId, UpdateAccountRequest request, CancellationToken cancellationToken = default);
    Task<Account> GetSystemAccountAsync(Guid companyId, SystemAccountRole role, CancellationToken cancellationToken = default);
    Task<int> EnsureDefaultChartOfAccountsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Journal Operations
    Task<JournalEntryDto> CreateDraftJournalEntryAsync(CreateJournalEntryRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostDraftJournalEntryAsync(Guid journalEntryId, Guid userId, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostJournalEntryAsync(JournalEntry entry, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> ReverseJournalEntryAsync(Guid journalEntryId, string reason, Guid userId, CancellationToken cancellationToken = default);
    Task<List<JournalEntryDto>> GetJournalEntriesAsync(Guid companyId, Guid? branchId = null, JournalStatus? status = null, DateTime? fromDate = null, DateTime? toDate = null, int limit = 50, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> GetJournalEntryByIdAsync(Guid journalEntryId, CancellationToken cancellationToken = default);

    // General Ledger & Opening Balances
    Task<GeneralLedgerReportDto> GetGeneralLedgerReportAsync(GeneralLedgerFilterDto filter, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostOpeningBalancesAsync(PostOpeningBalancesRequest request, Guid userId, CancellationToken cancellationToken = default);

    // Operational Module Integrations
    Task<JournalEntryDto> PostSaleInvoiceJournalAsync(Guid saleId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostSalesReturnJournalAsync(Guid salesReturnId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostCustomerPaymentJournalAsync(Guid paymentId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostCustomerPaymentReversalJournalAsync(Guid paymentId, string reason, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostSupplierInvoiceJournalAsync(Guid invoiceId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostSupplierReturnJournalAsync(Guid supplierReturnId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostSupplierPaymentJournalAsync(Guid paymentId, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> PostSupplierPaymentReversalJournalAsync(Guid paymentId, string reason, Guid? userId = null, CancellationToken cancellationToken = default);
}
