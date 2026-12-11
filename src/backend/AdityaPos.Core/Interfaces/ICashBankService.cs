using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;

namespace AdityaPos.Core.Interfaces;

public interface ICashBankService
{
    // Account Management
    Task<List<CashBankAccountDto>> GetAccountsAsync(Guid companyId, Guid? branchId = null, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<CashBankAccountDto> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<CashBankAccountDto> CreateAccountAsync(CreateCashBankAccountRequest request, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<CashBankAccountDto> UpdateAccountAsync(Guid accountId, UpdateCashBankAccountRequest request, CancellationToken cancellationToken = default);
    Task<int> EnsureDefaultAccountsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Transaction Ledger
    Task<List<CashBankTransactionDto>> GetTransactionsAsync(Guid accountId, DateTime? fromDate = null, DateTime? toDate = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<CashBankTransactionDto> CreateBankAdjustmentAsync(CreateBankAdjustmentRequest request, Guid userId, CancellationToken cancellationToken = default);

    // Operational Integrations
    Task<CashBankTransactionDto?> RecordSalePaymentAsync(Sale sale, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<CashBankTransactionDto?> RecordCustomerPaymentAsync(CustomerPayment payment, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<CashBankTransactionDto?> RecordCustomerPaymentReversalAsync(CustomerPayment payment, string reason, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<CashBankTransactionDto?> RecordSupplierPaymentAsync(SupplierPayment payment, Guid? userId = null, CancellationToken cancellationToken = default);
    Task<CashBankTransactionDto?> RecordSupplierPaymentReversalAsync(SupplierPayment payment, string reason, Guid? userId = null, CancellationToken cancellationToken = default);

    // Internal Transfers
    Task<InternalTransferDto> CreateInternalTransferAsync(CreateInternalTransferRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<InternalTransferDto>> GetInternalTransfersAsync(Guid companyId, DateTime? fromDate = null, DateTime? toDate = null, int limit = 50, CancellationToken cancellationToken = default);
    Task<InternalTransferDto> CancelInternalTransferAsync(Guid transferId, string reason, Guid userId, CancellationToken cancellationToken = default);

    // Bank Statement Import & Reconciliation
    Task<BankStatementImportResultDto> ImportBankStatementCsvAsync(BankStatementImportRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<BankReconciliationDto> StartBankReconciliationAsync(StartBankReconciliationRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<List<BankReconciliationDto>> GetBankReconciliationsAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<BankReconciliationDto> GetBankReconciliationByIdAsync(Guid reconciliationId, CancellationToken cancellationToken = default);
    Task<BankReconciliationDto> MatchTransactionAsync(MatchTransactionRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<BankReconciliationDto> UnmatchTransactionAsync(Guid reconciliationId, Guid statementLineId, Guid userId, CancellationToken cancellationToken = default);
    Task<BankReconciliationDto> CompleteBankReconciliationAsync(Guid reconciliationId, CompleteBankReconciliationRequest request, Guid userId, CancellationToken cancellationToken = default);
}
