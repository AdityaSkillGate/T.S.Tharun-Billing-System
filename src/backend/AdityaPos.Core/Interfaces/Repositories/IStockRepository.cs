using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Interfaces.Repositories;

/// <summary>
/// Repository interface for Inventory, Branch Stocks, and Ledger operations.
/// </summary>
public interface IStockRepository : IRepository<BranchStock>
{
    Task<BranchStock?> GetBranchStockAsync(Guid branchId, Guid productVariantId, CancellationToken cancellationToken = default);

    Task<List<BranchStock>> GetBranchStocksAsync(
        Guid branchId,
        string? search = null,
        bool onlyLowStock = false,
        CancellationToken cancellationToken = default);

    Task AddTransactionAsync(StockTransaction transaction, CancellationToken cancellationToken = default);

    Task<List<StockTransaction>> GetStockLedgerAsync(
        Guid? branchId,
        Guid? productVariantId,
        DateTime? fromDate,
        DateTime? toDate,
        StockTransactionType? transactionType,
        CancellationToken cancellationToken = default);

    Task<List<StockAdjustment>> GetStockAdjustmentsAsync(Guid? branchId, CancellationToken cancellationToken = default);

    Task AddAdjustmentAsync(StockAdjustment adjustment, CancellationToken cancellationToken = default);

    Task<List<StockTransfer>> GetStockTransfersAsync(
        Guid? branchId,
        StockTransferStatus? status,
        CancellationToken cancellationToken = default);

    Task<StockTransfer?> GetStockTransferByIdAsync(Guid transferId, CancellationToken cancellationToken = default);

    Task AddTransferAsync(StockTransfer transfer, CancellationToken cancellationToken = default);

    Task<List<StockCount>> GetStockCountsAsync(Guid? branchId, CancellationToken cancellationToken = default);

    Task<StockCount?> GetStockCountByIdAsync(Guid countId, CancellationToken cancellationToken = default);

    Task AddStockCountAsync(StockCount stockCount, CancellationToken cancellationToken = default);
}
