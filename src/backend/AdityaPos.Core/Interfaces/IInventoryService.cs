using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces;

public interface IInventoryService
{
    Task<BranchStock> StockInAsync(
        Guid branchId,
        Guid productVariantId,
        decimal quantity,
        StockTransactionType transactionType,
        string? referenceDoc,
        Guid? userId,
        string? reason,
        string? sourceDocType = null,
        Guid? sourceDocId = null,
        string? sourceDocNumber = null,
        CancellationToken cancellationToken = default);

    Task<BranchStock> StockOutAsync(
        Guid branchId,
        Guid productVariantId,
        decimal quantity,
        StockTransactionType transactionType,
        string? referenceDoc,
        Guid? userId,
        string? reason,
        string? sourceDocType = null,
        Guid? sourceDocId = null,
        string? sourceDocNumber = null,
        CancellationToken cancellationToken = default);

    Task<List<BranchStockDto>> GetBranchStockLevelsAsync(
        Guid branchId,
        string? search = null,
        bool onlyLowStock = false,
        CancellationToken cancellationToken = default);

    Task<List<ConsolidatedProductStockDto>> GetConsolidatedStockAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        string? search = null,
        Guid? categoryId = null,
        bool onlyLowStock = false,
        bool onlyOutOfStock = false,
        CancellationToken cancellationToken = default);

    Task<BranchStockDto?> GetProductStockDetailsAsync(
        Guid branchId,
        Guid productVariantId,
        CancellationToken cancellationToken = default);

    Task<InventorySummaryDto> GetInventorySummaryAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    Task<List<StockTransactionDto>> GetStockLedgerAsync(
        Guid? branchId,
        Guid? productVariantId,
        DateTime? fromDate,
        DateTime? toDate,
        StockTransactionType? transactionType,
        Guid? companyId = null,
        CancellationToken cancellationToken = default);

    Task<StockAdjustmentDto> CreateStockAdjustmentAsync(
        CreateStockAdjustmentRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<List<StockAdjustmentDto>> GetStockAdjustmentsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> CreateStockTransferAsync(
        CreateStockTransferRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> RequestStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> ApproveStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> RejectStockTransferAsync(
        Guid transferId,
        string reason,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> DispatchStockTransferAsync(
        Guid transferId,
        DispatchStockTransferRequest? request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> DispatchStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> ReceiveStockTransferAsync(
        Guid transferId,
        ReceiveStockTransferRequest? request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> ReceiveStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> CancelStockTransferAsync(
        Guid transferId,
        string reason,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> ResolveTransferDiscrepancyAsync(
        Guid transferId,
        ResolveTransferDiscrepancyRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<StockTransferDto> GetStockTransferByIdAsync(
        Guid transferId,
        CancellationToken cancellationToken = default);

    Task<List<StockTransferDto>> GetStockTransfersAsync(
        Guid? branchId = null,
        StockTransferStatus? status = null,
        TransferType? transferType = null,
        Guid? companyId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    Task<StockTransferDocumentDto> GetStockTransferDocumentAsync(
        Guid transferId,
        CancellationToken cancellationToken = default);

    Task<List<InTransitItemReportDto>> GetInTransitReportAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    Task<List<TransferDiscrepancyReportDto>> GetTransferDiscrepancyReportAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);

    Task<StockCountDto> CreateStockCountAsync(
        CreateStockCountRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<List<StockCountDto>> GetStockCountsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);

    Task<StockCountDto> ReconcileStockCountAsync(
        Guid countId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    Task<List<StockAlertDto>> GetStockAlertsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);
}
