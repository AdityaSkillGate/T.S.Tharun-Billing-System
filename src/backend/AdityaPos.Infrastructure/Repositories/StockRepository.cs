using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Repositories;

/// <summary>
/// Stock and Inventory repository implementation.
/// </summary>
public class StockRepository : Repository<BranchStock>, IStockRepository
{
    public StockRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<BranchStock?> GetBranchStockAsync(Guid branchId, Guid productVariantId, CancellationToken cancellationToken = default)
    {
        return await _context.BranchStocks
            .Include(bs => bs.ProductVariant)
                .ThenInclude(pv => pv!.Product)
            .Include(bs => bs.ProductVariant)
                .ThenInclude(pv => pv!.Unit)
            .FirstOrDefaultAsync(bs => bs.BranchId == branchId && bs.ProductVariantId == productVariantId, cancellationToken);
    }

    public async Task<List<BranchStock>> GetBranchStocksAsync(
        Guid branchId,
        string? search = null,
        bool onlyLowStock = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BranchStocks
            .AsNoTracking()
            .Include(bs => bs.Branch)
            .Include(bs => bs.ProductVariant)
                .ThenInclude(pv => pv!.Product)
            .Include(bs => bs.ProductVariant)
                .ThenInclude(pv => pv!.Unit)
            .Where(bs => bs.BranchId == branchId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(bs =>
                bs.ProductVariant != null &&
                (bs.ProductVariant.SKU.ToLower().Contains(s) ||
                 (bs.ProductVariant.VariantName != null && bs.ProductVariant.VariantName.ToLower().Contains(s)) ||
                 (bs.ProductVariant.Product != null && bs.ProductVariant.Product.Name.ToLower().Contains(s)) ||
                 (bs.ProductVariant.PrimaryBarcode != null && bs.ProductVariant.PrimaryBarcode.Contains(s))));
        }

        var list = await query.ToListAsync(cancellationToken);

        if (onlyLowStock)
        {
            list = list.Where(bs =>
            {
                var min = bs.MinStockLevel > 0 ? bs.MinStockLevel : (bs.ProductVariant?.ReorderLevel ?? 5m);
                return bs.AvailableStock <= min;
            }).ToList();
        }

        return list;
    }

    public async Task AddTransactionAsync(StockTransaction transaction, CancellationToken cancellationToken = default)
    {
        await _context.StockTransactions.AddAsync(transaction, cancellationToken);
    }

    public async Task<List<StockTransaction>> GetStockLedgerAsync(
        Guid? branchId,
        Guid? productVariantId,
        DateTime? fromDate,
        DateTime? toDate,
        StockTransactionType? transactionType,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransactions
            .AsNoTracking()
            .Include(t => t.Branch)
            .Include(t => t.ProductVariant)
                .ThenInclude(pv => pv!.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.BranchId == branchId.Value);

        if (productVariantId.HasValue)
            query = query.Where(t => t.ProductVariantId == productVariantId.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransactionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransactionDate <= toDate.Value);

        if (transactionType.HasValue)
            query = query.Where(t => t.TransactionType == transactionType.Value);

        return await query
            .OrderByDescending(t => t.TransactionDate)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<StockAdjustment>> GetStockAdjustmentsAsync(Guid? branchId, CancellationToken cancellationToken = default)
    {
        var query = _context.StockAdjustments
            .AsNoTracking()
            .Include(a => a.Branch)
            .Include(a => a.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(a => a.BranchId == branchId.Value);

        return await query
            .OrderByDescending(a => a.AdjustmentDate)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAdjustmentAsync(StockAdjustment adjustment, CancellationToken cancellationToken = default)
    {
        await _context.StockAdjustments.AddAsync(adjustment, cancellationToken);
    }

    public async Task<List<StockTransfer>> GetStockTransfersAsync(
        Guid? branchId,
        StockTransferStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransfers
            .AsNoTracking()
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.SourceBranchId == branchId.Value || t.DestinationBranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<StockTransfer?> GetStockTransferByIdAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        return await _context.StockTransfers
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken);
    }

    public async Task AddTransferAsync(StockTransfer transfer, CancellationToken cancellationToken = default)
    {
        await _context.StockTransfers.AddAsync(transfer, cancellationToken);
    }

    public async Task<List<StockCount>> GetStockCountsAsync(Guid? branchId, CancellationToken cancellationToken = default)
    {
        var query = _context.StockCounts
            .AsNoTracking()
            .Include(c => c.Branch)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(c => c.BranchId == branchId.Value);

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<StockCount?> GetStockCountByIdAsync(Guid countId, CancellationToken cancellationToken = default)
    {
        return await _context.StockCounts
            .Include(c => c.Branch)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .FirstOrDefaultAsync(c => c.Id == countId, cancellationToken);
    }

    public async Task AddStockCountAsync(StockCount stockCount, CancellationToken cancellationToken = default)
    {
        await _context.StockCounts.AddAsync(stockCount, cancellationToken);
    }
}
