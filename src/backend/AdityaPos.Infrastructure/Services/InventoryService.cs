using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class InventoryService : IInventoryService, IStockService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IStockRepository _stockRepository;
    private readonly IUnitOfWork _unitOfWork;

    // Full DI Constructor supporting the Repository Pattern
    public InventoryService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        IStockRepository stockRepository,
        IUnitOfWork unitOfWork)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentTenantService = currentTenantService ?? throw new ArgumentNullException(nameof(currentTenantService));
        _stockRepository = stockRepository ?? throw new ArgumentNullException(nameof(stockRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    // Backward-compatible constructor for unit tests
    public InventoryService(AppDbContext context, ICurrentTenantService currentTenantService)
        : this(context, currentTenantService, new StockRepository(context), new UnitOfWork(context))
    {
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId 
            ?? throw new UnauthorizedAccessException("Tenant context is required for inventory operations.");
    }

    public async Task<BranchStock> StockInAsync(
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
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

        var tenantId = RequireTenantId();

        // Idempotency check: if source document was already processed, avoid duplicate stock-in
        if (sourceDocId.HasValue && !string.IsNullOrEmpty(sourceDocType))
        {
            var existingTx = await _context.StockTransactions
                .FirstOrDefaultAsync(t => t.BranchId == branchId
                    && t.ProductVariantId == productVariantId
                    && t.SourceDocumentType == sourceDocType
                    && t.SourceDocumentId == sourceDocId.Value, cancellationToken);
            if (existingTx != null)
            {
                var existingStock = await _context.BranchStocks
                    .FirstOrDefaultAsync(s => s.BranchId == branchId && s.ProductVariantId == productVariantId, cancellationToken);
                if (existingStock != null) return existingStock;
            }
        }

        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);
        var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.Id == productVariantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Product variant with ID {productVariantId} not found.");

        var companyId = branch != null && branch.CompanyId != Guid.Empty ? branch.CompanyId : (Guid?)null;
        var productId = variant.ProductId != Guid.Empty ? variant.ProductId : (Guid?)null;

        var stock = await _context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == branchId && s.ProductVariantId == productVariantId, cancellationToken);

        if (stock == null)
        {
            stock = new BranchStock
            {
                TenantId = tenantId,
                CompanyId = companyId,
                BranchId = branchId,
                ProductId = productId,
                ProductVariantId = productVariantId,
                CurrentStock = 0m,
                AllocatedStock = 0m,
                MinStockLevel = variant.ReorderLevel > 0 ? variant.ReorderLevel : 5m,
                LastStockMovementAt = DateTime.UtcNow,
                Version = 1
            };
            await _context.BranchStocks.AddAsync(stock, cancellationToken);
        }

        if (!stock.CompanyId.HasValue && companyId.HasValue) stock.CompanyId = companyId;
        if (!stock.ProductId.HasValue && productId.HasValue) stock.ProductId = productId;

        var quantityBefore = stock.CurrentStock;
        stock.CurrentStock += quantity;
        stock.Version++;
        stock.LastStockMovementAt = DateTime.UtcNow;
        var quantityAfter = stock.CurrentStock;

        var transaction = new StockTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            ProductId = productId,
            ProductVariantId = productVariantId,
            TransactionType = transactionType,
            QuantityBefore = quantityBefore,
            QuantityIn = quantity,
            QuantityOut = 0m,
            BalanceAfter = quantityAfter,
            QuantityAfter = quantityAfter,
            SourceDocumentType = sourceDocType,
            SourceDocumentId = sourceDocId,
            SourceDocumentNumber = sourceDocNumber ?? referenceDoc,
            ReferenceDocument = referenceDoc ?? sourceDocNumber,
            UserId = userId,
            Reason = reason,
            Notes = reason,
            TransactionDate = DateTime.UtcNow
        };

        await _context.StockTransactions.AddAsync(transaction, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return stock;
    }

    public async Task<BranchStock> StockOutAsync(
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
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

        var tenantId = RequireTenantId();

        // Idempotency check: if source document was already processed, avoid duplicate stock-out
        if (sourceDocId.HasValue && !string.IsNullOrEmpty(sourceDocType))
        {
            var existingTx = await _context.StockTransactions
                .FirstOrDefaultAsync(t => t.BranchId == branchId
                    && t.ProductVariantId == productVariantId
                    && t.SourceDocumentType == sourceDocType
                    && t.SourceDocumentId == sourceDocId.Value, cancellationToken);
            if (existingTx != null)
            {
                var existingStock = await _context.BranchStocks
                    .FirstOrDefaultAsync(s => s.BranchId == branchId && s.ProductVariantId == productVariantId, cancellationToken);
                if (existingStock != null) return existingStock;
            }
        }

        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);
        var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.Id == productVariantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Product variant with ID {productVariantId} not found.");

        var companyId = branch != null && branch.CompanyId != Guid.Empty ? branch.CompanyId : (Guid?)null;
        var productId = variant.ProductId != Guid.Empty ? variant.ProductId : (Guid?)null;

        var stock = await _context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == branchId && s.ProductVariantId == productVariantId, cancellationToken);

        if (stock == null)
        {
            stock = new BranchStock
            {
                TenantId = tenantId,
                CompanyId = companyId,
                BranchId = branchId,
                ProductId = productId,
                ProductVariantId = productVariantId,
                CurrentStock = 0m,
                AllocatedStock = 0m,
                MinStockLevel = variant.ReorderLevel > 0 ? variant.ReorderLevel : 5m,
                LastStockMovementAt = DateTime.UtcNow,
                Version = 1
            };
            await _context.BranchStocks.AddAsync(stock, cancellationToken);
        }

        if (!stock.CompanyId.HasValue && companyId.HasValue) stock.CompanyId = companyId;
        if (!stock.ProductId.HasValue && productId.HasValue) stock.ProductId = productId;

        // Validate negative stock policy
        var invSetting = await _context.TenantInventorySettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        var allowNegativeStock = invSetting?.AllowNegativeStock ?? false;

        if (!allowNegativeStock && stock.AvailableStock < quantity)
        {
            var prodName = variant.VariantName ?? variant.SKU;
            var branchName = branch?.Name ?? "Branch";
            throw new InvalidOperationException(
                $"Insufficient stock for '{prodName}' ({variant.SKU}) in {branchName}. Available: {stock.AvailableStock}, Requested: {quantity}. Negative stock policy is disabled.");
        }

        var quantityBefore = stock.CurrentStock;
        stock.CurrentStock -= quantity;
        stock.Version++;
        stock.LastStockMovementAt = DateTime.UtcNow;
        var quantityAfter = stock.CurrentStock;

        var transaction = new StockTransaction
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            ProductId = productId,
            ProductVariantId = productVariantId,
            TransactionType = transactionType,
            QuantityBefore = quantityBefore,
            QuantityIn = 0m,
            QuantityOut = quantity,
            BalanceAfter = quantityAfter,
            QuantityAfter = quantityAfter,
            SourceDocumentType = sourceDocType,
            SourceDocumentId = sourceDocId,
            SourceDocumentNumber = sourceDocNumber ?? referenceDoc,
            ReferenceDocument = referenceDoc ?? sourceDocNumber,
            UserId = userId,
            Reason = reason,
            Notes = reason,
            TransactionDate = DateTime.UtcNow
        };

        await _context.StockTransactions.AddAsync(transaction, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return stock;
    }

    public async Task<List<BranchStockDto>> GetBranchStockLevelsAsync(
        Guid branchId,
        string? search = null,
        bool onlyLowStock = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BranchStocks
            .Include(s => s.Branch)
                .ThenInclude(b => b!.Company)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Category)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Brand)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Unit)
            .Where(s => s.BranchId == branchId
                && s.ProductVariant != null && s.ProductVariant.IsActive && !s.ProductVariant.IsDeleted
                && s.ProductVariant.Product != null && s.ProductVariant.Product.IsActive && !s.ProductVariant.Product.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var tokens = search.Trim().ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var token in tokens)
            {
                var s = token;
                query = query.Where(x =>
                    x.ProductVariant!.SKU.ToLower().Contains(s) ||
                    (x.ProductVariant.PrimaryBarcode != null && x.ProductVariant.PrimaryBarcode.ToLower().Contains(s)) ||
                    x.ProductVariant.Product!.Name.ToLower().Contains(s) ||
                    (x.ProductVariant.Product.AliasName != null && x.ProductVariant.Product.AliasName.ToLower().Contains(s)) ||
                    (x.ProductVariant.VariantName != null && x.ProductVariant.VariantName.ToLower().Contains(s)) ||
                    (x.ProductVariant.Product.Brand != null && x.ProductVariant.Product.Brand.Name.ToLower().Contains(s)) ||
                    (x.ProductVariant.Product.Category != null && x.ProductVariant.Product.Category.Name.ToLower().Contains(s)));
            }
        }

        var stocks = await query.ToListAsync(cancellationToken);

        var result = stocks.Select(s =>
        {
            var variant = s.ProductVariant;
            var product = variant?.Product;
            var available = s.AvailableStock;
            var minLevel = s.MinStockLevel > 0 ? s.MinStockLevel : (variant?.ReorderLevel ?? 5m);

            string status = "Healthy";
            if (available <= 0)
                status = "OutOfStock";
            else if (available <= minLevel)
                status = "LowStock";

            var purchasePrice = variant?.PurchasePrice ?? 0m;

            return new BranchStockDto
            {
                Id = s.Id,
                CompanyId = s.CompanyId ?? s.Branch?.CompanyId,
                CompanyName = s.Branch?.Company?.TradeName ?? s.Branch?.Company?.LegalName ?? string.Empty,
                BranchId = s.BranchId,
                BranchName = s.Branch?.Name ?? string.Empty,
                BranchCode = s.Branch?.BranchCode ?? string.Empty,
                ProductId = s.ProductId ?? variant?.ProductId,
                ProductVariantId = s.ProductVariantId,
                ProductName = product?.Name ?? string.Empty,
                AliasName = product?.AliasName,
                ProductCode = product?.Code ?? string.Empty,
                VariantName = variant?.VariantName ?? string.Empty,
                SKU = variant?.SKU ?? string.Empty,
                Barcode = variant?.PrimaryBarcode,
                CategoryName = product?.Category?.Name ?? string.Empty,
                BrandName = product?.Brand?.Name ?? string.Empty,
                UnitName = variant?.Unit?.Name ?? string.Empty,
                CurrentStock = s.CurrentStock,
                AllocatedStock = s.AllocatedStock,
                AvailableStock = s.AvailableStock,
                MinStockLevel = minLevel,
                MaxStockLevel = s.MaxStockLevel,
                ReorderPoint = s.ReorderPoint,
                PurchasePrice = purchasePrice,
                SellingPrice = variant?.SellingPrice ?? 0m,
                StockValue = Math.Round(s.CurrentStock * purchasePrice, 2),
                Status = status,
                LastStockMovementAt = s.LastStockMovementAt
            };
        });

        if (onlyLowStock)
        {
            result = result.Where(x => x.Status == "LowStock" || x.Status == "OutOfStock");
        }

        return result.OrderBy(x => x.ProductName).ThenBy(x => x.VariantName).ToList();
    }

    public async Task<List<ConsolidatedProductStockDto>> GetConsolidatedStockAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        string? search = null,
        Guid? categoryId = null,
        bool onlyLowStock = false,
        bool onlyOutOfStock = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var branchQuery = _context.Branches
            .Include(b => b.Company)
            .Where(b => b.TenantId == tenantId && b.IsActive);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.Id == branchId.Value);

        var targetBranches = await branchQuery.OrderBy(b => b.Name).ToListAsync(cancellationToken);
        var targetBranchIds = targetBranches.Select(b => b.Id).ToList();

        var variantQuery = _context.ProductVariants
            .Include(v => v.Product!)
                .ThenInclude(p => p.Category)
            .Include(v => v.Product!)
                .ThenInclude(p => p.Brand)
            .Include(v => v.Unit)
            .Include(v => v.TaxRate)
            .Where(v => v.TenantId == tenantId && v.IsActive);

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            variantQuery = variantQuery.Where(v => v.Product!.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var tokens = search.Trim().ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var token in tokens)
            {
                var s = token;
                variantQuery = variantQuery.Where(v =>
                    v.SKU.ToLower().Contains(s) ||
                    (v.PrimaryBarcode != null && v.PrimaryBarcode.ToLower().Contains(s)) ||
                    v.Product!.Name.ToLower().Contains(s) ||
                    (v.Product.AliasName != null && v.Product.AliasName.ToLower().Contains(s)) ||
                    (v.VariantName != null && v.VariantName.ToLower().Contains(s)) ||
                    (v.Product.Brand != null && v.Product.Brand.Name.ToLower().Contains(s)) ||
                    (v.Product.Category != null && v.Product.Category.Name.ToLower().Contains(s)));
            }
        }

        var variants = await variantQuery.OrderBy(v => v.Product!.Name).ThenBy(v => v.VariantName).ToListAsync(cancellationToken);
        var variantIds = variants.Select(v => v.Id).ToList();

        var branchStocks = await _context.BranchStocks
            .Where(bs => bs.TenantId == tenantId && targetBranchIds.Contains(bs.BranchId) && variantIds.Contains(bs.ProductVariantId))
            .ToListAsync(cancellationToken);

        var stockLookup = branchStocks.ToLookup(bs => bs.ProductVariantId);

        var result = new List<ConsolidatedProductStockDto>();

        foreach (var variant in variants)
        {
            var product = variant.Product;
            var variantStocks = stockLookup[variant.Id].ToDictionary(bs => bs.BranchId);

            var branchItems = new List<BranchStockItemDto>();
            decimal totalAvail = 0m;
            decimal totalCurr = 0m;
            decimal totalVal = 0m;

            foreach (var br in targetBranches)
            {
                variantStocks.TryGetValue(br.Id, out var bs);
                var curr = bs?.CurrentStock ?? 0m;
                var alloc = bs?.AllocatedStock ?? 0m;
                var avail = curr - alloc;
                var minLvl = bs?.MinStockLevel > 0 ? bs.MinStockLevel : variant.ReorderLevel;
                var val = Math.Round(curr * variant.PurchasePrice, 2);

                string status = "Healthy";
                if (avail <= 0)
                    status = "OutOfStock";
                else if (avail <= minLvl)
                    status = "LowStock";

                totalAvail += avail;
                totalCurr += curr;
                totalVal += val;

                branchItems.Add(new BranchStockItemDto
                {
                    BranchId = br.Id,
                    BranchName = br.Name,
                    BranchCode = br.BranchCode,
                    CompanyId = br.CompanyId,
                    CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? string.Empty,
                    CurrentStock = curr,
                    AllocatedStock = alloc,
                    AvailableStock = avail,
                    MinStockLevel = minLvl,
                    StockValue = val,
                    Status = status,
                    LastStockMovementAt = bs?.LastStockMovementAt ?? DateTime.UtcNow
                });
            }

            if (onlyOutOfStock && totalAvail > 0)
                continue;

            if (onlyLowStock && (totalAvail > variant.ReorderLevel && !branchItems.Any(b => b.Status == "LowStock" || b.Status == "OutOfStock")))
                continue;

            result.Add(new ConsolidatedProductStockDto
            {
                ProductId = variant.ProductId,
                ProductName = product?.Name ?? string.Empty,
                AliasName = product?.AliasName,
                ProductCode = product?.Code ?? string.Empty,
                CategoryName = product?.Category?.Name ?? string.Empty,
                BrandName = product?.Brand?.Name ?? string.Empty,
                ProductVariantId = variant.Id,
                VariantName = variant.VariantName,
                SKU = variant.SKU,
                Barcode = variant.PrimaryBarcode,
                UnitName = variant.Unit?.Name ?? string.Empty,
                PurchasePrice = variant.PurchasePrice,
                SellingPrice = variant.SellingPrice,
                TaxRatePercentage = variant.TaxRate?.RatePercentage ?? 18.00m,
                ReorderLevel = variant.ReorderLevel,
                TotalAvailableStock = totalAvail,
                TotalCurrentStock = totalCurr,
                TotalStockValue = totalVal,
                BranchStocks = branchItems
            });
        }

        return result;
    }

    public async Task<BranchStockDto?> GetProductStockDetailsAsync(
        Guid branchId,
        Guid productVariantId,
        CancellationToken cancellationToken = default)
    {
        var stock = await _context.BranchStocks
            .Include(s => s.Branch)
                .ThenInclude(b => b!.Company)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Category)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Brand)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Unit)
            .FirstOrDefaultAsync(s => s.BranchId == branchId && s.ProductVariantId == productVariantId, cancellationToken);

        if (stock == null) return null;

        var variant = stock.ProductVariant;
        var product = variant?.Product;
        var available = stock.AvailableStock;
        var minLevel = stock.MinStockLevel > 0 ? stock.MinStockLevel : (variant?.ReorderLevel ?? 5m);

        string status = "Healthy";
        if (available <= 0)
            status = "OutOfStock";
        else if (available <= minLevel)
            status = "LowStock";

        var purchasePrice = variant?.PurchasePrice ?? 0m;

        return new BranchStockDto
        {
            Id = stock.Id,
            CompanyId = stock.CompanyId ?? stock.Branch?.CompanyId,
            CompanyName = stock.Branch?.Company?.TradeName ?? stock.Branch?.Company?.LegalName ?? string.Empty,
            BranchId = stock.BranchId,
            BranchName = stock.Branch?.Name ?? string.Empty,
            BranchCode = stock.Branch?.BranchCode ?? string.Empty,
            ProductId = stock.ProductId ?? variant?.ProductId,
            ProductVariantId = stock.ProductVariantId,
            ProductName = product?.Name ?? string.Empty,
            ProductCode = product?.Code ?? string.Empty,
            VariantName = variant?.VariantName ?? string.Empty,
            SKU = variant?.SKU ?? string.Empty,
            Barcode = variant?.PrimaryBarcode,
            CategoryName = product?.Category?.Name ?? string.Empty,
            BrandName = product?.Brand?.Name ?? string.Empty,
            UnitName = variant?.Unit?.Name ?? string.Empty,
            CurrentStock = stock.CurrentStock,
            AllocatedStock = stock.AllocatedStock,
            AvailableStock = stock.AvailableStock,
            MinStockLevel = minLevel,
            MaxStockLevel = stock.MaxStockLevel,
            ReorderPoint = stock.ReorderPoint,
            PurchasePrice = purchasePrice,
            SellingPrice = variant?.SellingPrice ?? 0m,
            StockValue = Math.Round(stock.CurrentStock * purchasePrice, 2),
            Status = status,
            LastStockMovementAt = stock.LastStockMovementAt
        };
    }

    public async Task<InventorySummaryDto> GetInventorySummaryAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var branchQuery = _context.Branches
            .Include(b => b.Company)
            .Where(b => b.TenantId == tenantId && b.IsActive);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            branchQuery = branchQuery.Where(b => b.Id == branchId.Value);

        var branches = await branchQuery.OrderBy(b => b.Name).ToListAsync(cancellationToken);
        var branchIds = branches.Select(b => b.Id).ToList();

        var stocks = await _context.BranchStocks
            .Include(s => s.Branch)
                .ThenInclude(b => b!.Company)
            .Include(s => s.ProductVariant)
                .ThenInclude(v => v!.Product)
            .Where(s => s.TenantId == tenantId && branchIds.Contains(s.BranchId)
                && s.ProductVariant != null && s.ProductVariant.IsActive && !s.ProductVariant.IsDeleted
                && s.ProductVariant.Product != null && s.ProductVariant.Product.IsActive && !s.ProductVariant.Product.IsDeleted)
            .ToListAsync(cancellationToken);

        int totalProducts = await _context.Products.CountAsync(p => p.TenantId == tenantId && p.IsActive && !p.IsDeleted, cancellationToken);
        int totalVariants = await _context.ProductVariants.CountAsync(v => v.TenantId == tenantId && v.IsActive && !v.IsDeleted, cancellationToken);

        decimal totalQty = stocks.Sum(s => s.CurrentStock);
        decimal totalVal = stocks.Sum(s => Math.Round(s.CurrentStock * (s.ProductVariant?.PurchasePrice ?? 0m), 2));

        int lowCount = 0;
        int outCount = 0;
        int healthyCount = 0;

        foreach (var s in stocks)
        {
            var avail = s.AvailableStock;
            var min = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);
            if (avail <= 0) outCount++;
            else if (avail <= min) lowCount++;
            else healthyCount++;
        }

        var branchSummaries = branches.Select(b =>
        {
            var bStocks = stocks.Where(s => s.BranchId == b.Id).ToList();
            int bLow = 0;
            int bOut = 0;
            foreach (var s in bStocks)
            {
                var avail = s.AvailableStock;
                var min = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);
                if (avail <= 0) bOut++;
                else if (avail <= min) bLow++;
            }
            return new BranchInventorySummaryDto
            {
                BranchId = b.Id,
                BranchName = b.Name,
                BranchCode = b.BranchCode,
                CompanyId = b.CompanyId,
                CompanyName = b.Company?.TradeName ?? b.Company?.LegalName ?? string.Empty,
                TotalStockQuantity = bStocks.Sum(s => s.CurrentStock),
                TotalStockValue = bStocks.Sum(s => Math.Round(s.CurrentStock * (s.ProductVariant?.PurchasePrice ?? 0m), 2)),
                DistinctVariantCount = bStocks.Count,
                LowStockCount = bLow,
                OutOfStockCount = bOut
            };
        }).ToList();

        var companySummaries = branches
            .Where(b => b.Company != null)
            .GroupBy(b => b.Company!)
            .Select(g =>
            {
                var comp = g.Key;
                var compBranchIds = g.Select(b => b.Id).ToList();
                var cStocks = stocks.Where(s => compBranchIds.Contains(s.BranchId)).ToList();
                int cLow = 0;
                int cOut = 0;
                foreach (var s in cStocks)
                {
                    var avail = s.AvailableStock;
                    var min = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);
                    if (avail <= 0) cOut++;
                    else if (avail <= min) cLow++;
                }
                return new CompanyInventorySummaryDto
                {
                    CompanyId = comp.Id,
                    CompanyName = comp.TradeName ?? comp.LegalName ?? string.Empty,
                    CompanyGstin = comp.GSTIN ?? string.Empty,
                    TotalStockQuantity = cStocks.Sum(s => s.CurrentStock),
                    TotalStockValue = cStocks.Sum(s => Math.Round(s.CurrentStock * (s.ProductVariant?.PurchasePrice ?? 0m), 2)),
                    DistinctVariantCount = cStocks.Select(s => s.ProductVariantId).Distinct().Count(),
                    LowStockCount = cLow,
                    OutOfStockCount = cOut
                };
            }).ToList();

        return new InventorySummaryDto
        {
            TotalDistinctProducts = totalProducts,
            TotalDistinctVariants = totalVariants,
            TotalStockQuantity = totalQty,
            TotalStockValue = totalVal,
            LowStockCount = lowCount,
            OutOfStockCount = outCount,
            HealthyStockCount = healthyCount,
            BranchSummaries = branchSummaries,
            CompanySummaries = companySummaries
        };
    }

    public async Task<List<StockTransactionDto>> GetStockLedgerAsync(
        Guid? branchId,
        Guid? productVariantId,
        DateTime? fromDate,
        DateTime? toDate,
        StockTransactionType? transactionType,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransactions
            .Include(t => t.Branch)
                .ThenInclude(b => b!.Company)
            .Include(t => t.ProductVariant!)
                .ThenInclude(v => v.Product)
            .AsQueryable();

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(t => t.CompanyId == companyId.Value || t.Branch!.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.BranchId == branchId.Value);

        if (productVariantId.HasValue && productVariantId.Value != Guid.Empty)
            query = query.Where(t => t.ProductVariantId == productVariantId.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransactionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransactionDate <= toDate.Value);

        if (transactionType.HasValue)
            query = query.Where(t => t.TransactionType == transactionType.Value);

        var list = await query
            .OrderByDescending(t => t.TransactionDate)
            .Take(300)
            .ToListAsync(cancellationToken);

        return list.Select(t => new StockTransactionDto
        {
            Id = t.Id,
            CompanyId = t.CompanyId ?? t.Branch?.CompanyId,
            CompanyName = t.Branch?.Company?.TradeName ?? t.Branch?.Company?.LegalName ?? string.Empty,
            BranchId = t.BranchId,
            BranchName = t.Branch?.Name ?? string.Empty,
            ProductId = t.ProductId ?? t.ProductVariant?.ProductId,
            ProductVariantId = t.ProductVariantId,
            ProductName = t.ProductVariant?.Product?.Name ?? string.Empty,
            VariantName = t.ProductVariant?.VariantName ?? string.Empty,
            SKU = t.ProductVariant?.SKU ?? string.Empty,
            TransactionType = t.TransactionType,
            TransactionTypeName = t.TransactionType.ToString(),
            QuantityBefore = t.QuantityBefore,
            QuantityIn = t.QuantityIn,
            QuantityOut = t.QuantityOut,
            BalanceAfter = t.BalanceAfter,
            QuantityAfter = t.QuantityAfter > 0 ? t.QuantityAfter : t.BalanceAfter,
            SourceDocumentType = t.SourceDocumentType,
            SourceDocumentId = t.SourceDocumentId,
            SourceDocumentNumber = t.SourceDocumentNumber ?? t.ReferenceDocument,
            ReferenceDocument = t.ReferenceDocument,
            UserId = t.UserId,
            Reason = t.Reason,
            Notes = t.Notes ?? t.Reason,
            TransactionDate = t.TransactionDate
        }).ToList();
    }

    public async Task<StockAdjustmentDto> CreateStockAdjustmentAsync(
        CreateStockAdjustmentRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("At least one product variant item is required for stock adjustment.");

        if (string.IsNullOrWhiteSpace(request.Notes) && request.Reason == 0)
            throw new ArgumentException("A mandatory reason or notes are required to execute a stock adjustment.");

        var adjustmentCount = await _context.StockAdjustments.CountAsync(cancellationToken);
        var adjustmentNumber = $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{(adjustmentCount + 1):D4}";

        var adjustment = new StockAdjustment
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            AdjustmentNumber = adjustmentNumber,
            AdjustmentDate = DateTime.UtcNow,
            Reason = request.Reason,
            Notes = request.Notes,
            IsApproved = true,
            ApprovedByUserId = userId,
            ApprovedAt = DateTime.UtcNow
        };

        foreach (var itemReq in request.Items)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.TaxRate)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Product variant with ID {itemReq.ProductVariantId} not found.");

            decimal? normalizedEffectiveSellingPrice = null;
            if (itemReq.SellingPrice.HasValue && itemReq.SellingPrice.Value > 0)
            {
                var gstRate = variant.TaxRate?.RatePercentage ?? 18.00m;
                var rawSelling = Math.Round(itemReq.SellingPrice.Value, 2);
                normalizedEffectiveSellingPrice = itemReq.IsSellingPriceGstInclusive
                    ? rawSelling
                    : Math.Round(rawSelling * (1m + (gstRate / 100m)), 2);

                variant.SellingPrice = normalizedEffectiveSellingPrice.Value;
            }

            if (itemReq.UnitCost > 0)
            {
                variant.PurchasePrice = Math.Round(itemReq.UnitCost, 2);
            }

            var adjItem = new StockAdjustmentItem
            {
                TenantId = tenantId,
                ProductVariantId = itemReq.ProductVariantId,
                AdjustmentType = itemReq.AdjustmentType,
                Quantity = itemReq.Quantity,
                UnitCost = itemReq.UnitCost,
                SellingPrice = itemReq.SellingPrice.HasValue && itemReq.SellingPrice.Value > 0
                    ? Math.Round(itemReq.SellingPrice.Value, 2)
                    : null,
                IsSellingPriceGstInclusive = itemReq.IsSellingPriceGstInclusive,
                EffectiveSellingPrice = normalizedEffectiveSellingPrice,
                Notes = itemReq.Notes
            };
            adjustment.Items.Add(adjItem);

            // Execute inventory movement directly with source document traceability
            if (itemReq.AdjustmentType == StockAdjustmentType.Increase)
            {
                await StockInAsync(
                    request.BranchId,
                    itemReq.ProductVariantId,
                    itemReq.Quantity,
                    StockTransactionType.StockAdjustmentPlus,
                    adjustmentNumber,
                    userId,
                    !string.IsNullOrWhiteSpace(itemReq.Notes) ? itemReq.Notes : request.Reason.ToString(),
                    sourceDocType: "StockAdjustment",
                    sourceDocId: adjustment.Id,
                    sourceDocNumber: adjustmentNumber,
                    cancellationToken: cancellationToken);
            }
            else
            {
                var txType = request.Reason switch
                {
                    StockAdjustmentReason.Damaged => StockTransactionType.DamagedStock,
                    StockAdjustmentReason.Expired => StockTransactionType.ExpiredStock,
                    _ => StockTransactionType.StockAdjustmentMinus
                };

                await StockOutAsync(
                    request.BranchId,
                    itemReq.ProductVariantId,
                    itemReq.Quantity,
                    txType,
                    adjustmentNumber,
                    userId,
                    !string.IsNullOrWhiteSpace(itemReq.Notes) ? itemReq.Notes : request.Reason.ToString(),
                    sourceDocType: "StockAdjustment",
                    sourceDocId: adjustment.Id,
                    sourceDocNumber: adjustmentNumber,
                    cancellationToken: cancellationToken);
            }
        }

        await _context.StockAdjustments.AddAsync(adjustment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetStockAdjustmentByIdAsync(adjustment.Id, cancellationToken);
    }

    private async Task<StockAdjustmentDto> GetStockAdjustmentByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var adj = await _context.StockAdjustments
            .Include(a => a.Branch)
            .Include(a => a.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstAsync(a => a.Id == id, cancellationToken);

        return new StockAdjustmentDto
        {
            Id = adj.Id,
            BranchId = adj.BranchId,
            BranchName = adj.Branch?.Name ?? string.Empty,
            AdjustmentNumber = adj.AdjustmentNumber,
            AdjustmentDate = adj.AdjustmentDate,
            Reason = adj.Reason,
            ReasonName = adj.Reason.ToString(),
            Notes = adj.Notes,
            IsApproved = adj.IsApproved,
            Items = adj.Items.Select(i => new StockAdjustmentItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                AdjustmentType = i.AdjustmentType,
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
                SellingPrice = i.SellingPrice,
                IsSellingPriceGstInclusive = i.IsSellingPriceGstInclusive,
                EffectiveSellingPrice = i.EffectiveSellingPrice,
                Notes = i.Notes
            }).ToList()
        };
    }

    public async Task<List<StockAdjustmentDto>> GetStockAdjustmentsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockAdjustments
            .Include(a => a.Branch)
            .Include(a => a.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(a => a.BranchId == branchId.Value);

        var list = await query.OrderByDescending(a => a.AdjustmentDate).ToListAsync(cancellationToken);

        return list.Select(adj => new StockAdjustmentDto
        {
            Id = adj.Id,
            BranchId = adj.BranchId,
            BranchName = adj.Branch?.Name ?? string.Empty,
            AdjustmentNumber = adj.AdjustmentNumber,
            AdjustmentDate = adj.AdjustmentDate,
            Reason = adj.Reason,
            ReasonName = adj.Reason.ToString(),
            Notes = adj.Notes,
            IsApproved = adj.IsApproved,
            Items = adj.Items.Select(i => new StockAdjustmentItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                AdjustmentType = i.AdjustmentType,
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
                SellingPrice = i.SellingPrice,
                IsSellingPriceGstInclusive = i.IsSellingPriceGstInclusive,
                EffectiveSellingPrice = i.EffectiveSellingPrice,
                Notes = i.Notes
            }).ToList()
        }).ToList();
    }

    public async Task<StockTransferDto> CreateStockTransferAsync(
        CreateStockTransferRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        if (request.SourceBranchId == request.DestinationBranchId)
            throw new InvalidOperationException("Source and Destination branches cannot be the same.");

        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("Stock transfer must contain at least one item.", nameof(request.Items));

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException($"Quantity for product variant {item.ProductVariantId} must be greater than zero.");
        }

        var tenantId = RequireTenantId();

        var sourceBranch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == request.SourceBranchId, cancellationToken)
            ?? throw new KeyNotFoundException($"Source branch {request.SourceBranchId} not found.");

        var destBranch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == request.DestinationBranchId, cancellationToken)
            ?? throw new KeyNotFoundException($"Destination branch {request.DestinationBranchId} not found.");

        var srcCompId = sourceBranch.CompanyId != Guid.Empty ? sourceBranch.CompanyId : (Guid?)null;
        var dstCompId = destBranch.CompanyId != Guid.Empty ? destBranch.CompanyId : (Guid?)null;

        // Check if both branches belong to the same company/GSTIN or different companies
        var isSameCompany = srcCompId.HasValue 
            && dstCompId.HasValue 
            && srcCompId.Value == dstCompId.Value;
        var transferType = isSameCompany ? TransferType.SameCompany : TransferType.InterCompany;

        var count = await _context.StockTransfers.CountAsync(cancellationToken);
        var transferNumber = $"TRF-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";
        var deliveryChallanNumber = $"DC-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var transfer = new StockTransfer
        {
            TenantId = tenantId,
            SourceBranchId = request.SourceBranchId,
            DestinationBranchId = request.DestinationBranchId,
            SourceCompanyId = srcCompId,
            DestinationCompanyId = dstCompId,
            TransferType = transferType,
            TransferNumber = transferNumber,
            DeliveryChallanNumber = deliveryChallanNumber,
            TransferDate = DateTime.UtcNow,
            Status = StockTransferStatus.Draft,
            Notes = request.Notes,
            IsInterCompanyStatutoryPosted = false,
            InterCompanyBlockReason = !isSameCompany
                ? "Inter-company statutory transfer pending proprietor's GST accountant configuration for cross-company invoice series and tax rules."
                : null
        };

        // Capture cost price for valuation & Rule 55 Delivery Challan
        foreach (var item in request.Items)
        {
            var variant = await _context.ProductVariants
                .FirstOrDefaultAsync(v => v.Id == item.ProductVariantId, cancellationToken);
            var unitCost = variant?.PurchasePrice ?? 0m;

            transfer.Items.Add(new StockTransferItem
            {
                TenantId = tenantId,
                ProductVariantId = item.ProductVariantId,
                QuantityRequested = item.Quantity,
                QuantityDispatched = 0m,
                QuantityReceived = 0m,
                QuantityInTransit = 0m,
                QuantityDamaged = 0m,
                QuantityMissing = 0m,
                UnitCost = unitCost,
                DiscrepancyReason = DiscrepancyReason.None,
                IsDiscrepancyResolved = false
            });
        }

        await _context.StockTransfers.AddAsync(transfer, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetStockTransferByIdAsync(transfer.Id, cancellationToken);
    }

    public async Task<StockTransferDto> RequestStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status != StockTransferStatus.Draft)
            throw new InvalidOperationException($"Cannot submit request for transfer with status '{transfer.Status}'. Transfer must be in 'Draft' status.");

        transfer.Status = StockTransferStatus.Requested;
        transfer.RequestedAt = DateTime.UtcNow;
        transfer.RequestedByUserId = userId;
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> ApproveStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status != StockTransferStatus.Draft && 
            transfer.Status != StockTransferStatus.Requested && 
            transfer.Status != StockTransferStatus.PendingApproval)
        {
            throw new InvalidOperationException($"Cannot approve transfer with status '{transfer.Status}'.");
        }

        // Verify stock availability at source branch
        foreach (var item in transfer.Items)
        {
            var stock = await _context.BranchStocks
                .FirstOrDefaultAsync(s => s.BranchId == transfer.SourceBranchId && s.ProductVariantId == item.ProductVariantId, cancellationToken);
            var available = stock != null ? (stock.CurrentStock - stock.AllocatedStock) : 0m;
            if (available < item.QuantityRequested)
            {
                throw new InvalidOperationException($"Insufficient stock at source branch for variant {item.ProductVariantId}. Available: {available}, Requested: {item.QuantityRequested}.");
            }
        }

        transfer.Status = StockTransferStatus.Approved;
        transfer.ApprovedAt = DateTime.UtcNow;
        transfer.ApprovedByUserId = userId;
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> RejectStockTransferAsync(
        Guid transferId,
        string reason,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status != StockTransferStatus.Draft && 
            transfer.Status != StockTransferStatus.Requested && 
            transfer.Status != StockTransferStatus.PendingApproval)
        {
            throw new InvalidOperationException($"Cannot reject transfer with status '{transfer.Status}'.");
        }

        transfer.Status = StockTransferStatus.Rejected;
        transfer.RejectedAt = DateTime.UtcNow;
        transfer.RejectedByUserId = userId;
        transfer.RejectionReason = !string.IsNullOrWhiteSpace(reason) ? reason : "Transfer request rejected by manager.";
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> DispatchStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        return await DispatchStockTransferAsync(transferId, null, userId, cancellationToken);
    }

    public async Task<StockTransferDto> DispatchStockTransferAsync(
        Guid transferId,
        DispatchStockTransferRequest? request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status == StockTransferStatus.Dispatched || transfer.Status == StockTransferStatus.Received)
            throw new InvalidOperationException($"Stock transfer {transfer.TransferNumber} has already been dispatched/processed.");

        if (transfer.Status != StockTransferStatus.Approved && 
            transfer.Status != StockTransferStatus.Draft && 
            transfer.Status != StockTransferStatus.Requested && 
            transfer.Status != StockTransferStatus.PendingApproval)
        {
            throw new InvalidOperationException($"Cannot dispatch transfer with status '{transfer.Status}'.");
        }

        // Update transport information if provided
        if (request != null)
        {
            if (!string.IsNullOrWhiteSpace(request.VehicleNumber)) transfer.VehicleNumber = request.VehicleNumber;
            if (!string.IsNullOrWhiteSpace(request.TransportMode)) transfer.TransportMode = request.TransportMode;
            if (!string.IsNullOrWhiteSpace(request.DriverName)) transfer.DriverName = request.DriverName;
            if (!string.IsNullOrWhiteSpace(request.DriverPhone)) transfer.DriverPhone = request.DriverPhone;
            if (!string.IsNullOrWhiteSpace(request.Notes)) transfer.Notes = (transfer.Notes + " " + request.Notes).Trim();
        }

        // Decrement source branch stock and move full dispatched quantity into In-Transit
        foreach (var item in transfer.Items)
        {
            decimal qtyToDispatch = item.QuantityRequested;
            if (request?.Items != null && request.Items.Any())
            {
                var lineReq = request.Items.FirstOrDefault(i => i.ProductVariantId == item.ProductVariantId);
                if (lineReq != null) qtyToDispatch = lineReq.QuantityDispatched;
            }

            if (qtyToDispatch <= 0)
                continue;

            item.QuantityDispatched = qtyToDispatch;
            item.QuantityInTransit = qtyToDispatch;

            await StockOutAsync(
                transfer.SourceBranchId,
                item.ProductVariantId,
                item.QuantityDispatched,
                StockTransactionType.BranchTransferOut,
                transfer.DeliveryChallanNumber ?? transfer.TransferNumber,
                userId,
                $"Branch transfer out to destination branch {transfer.DestinationBranch?.Name ?? transfer.DestinationBranchId.ToString()}",
                sourceDocType: "StockTransfer",
                sourceDocId: transfer.Id,
                sourceDocNumber: transfer.TransferNumber,
                cancellationToken: cancellationToken);
        }

        if (transfer.TransferType == TransferType.InterCompany)
        {
            transfer.IsInterCompanyStatutoryPosted = false;
            transfer.InterCompanyBlockReason = "Inter-company statutory transfer pending proprietor's GST accountant configuration for cross-company invoice series and tax rules.";
        }

        transfer.Status = StockTransferStatus.Dispatched;
        transfer.DispatchedAt = DateTime.UtcNow;
        transfer.DispatchedByUserId = userId;
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> ReceiveStockTransferAsync(
        Guid transferId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        return await ReceiveStockTransferAsync(transferId, null, userId, cancellationToken);
    }

    public async Task<StockTransferDto> ReceiveStockTransferAsync(
        Guid transferId,
        ReceiveStockTransferRequest? request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status != StockTransferStatus.Dispatched && transfer.Status != StockTransferStatus.PartiallyReceived)
            throw new InvalidOperationException($"Cannot receive transfer with status '{transfer.Status}'. Transfer must be 'Dispatched' or 'PartiallyReceived'.");

        var hasAnyDiscrepancy = false;

        // Process line items: Invariant: Dispatched = Received + InTransit + Damaged + Missing
        foreach (var item in transfer.Items)
        {
            if (item.QuantityInTransit <= 0)
                continue;

            var reqItem = request?.Items?.FirstOrDefault(ri => ri.ProductVariantId == item.ProductVariantId);
            decimal receivedGood;
            decimal damaged = 0m;
            decimal missing = 0m;

            if (reqItem != null)
            {
                if (reqItem.ReceivedQuantity < 0 || reqItem.DamagedQuantity < 0 || reqItem.MissingQuantity < 0)
                    throw new ArgumentException($"Quantities for variant {item.ProductVariantId} cannot be negative.");

                var totalReported = reqItem.ReceivedQuantity + reqItem.DamagedQuantity + reqItem.MissingQuantity;
                if (totalReported > item.QuantityInTransit)
                {
                    throw new InvalidOperationException(
                        $"Total reported quantity ({totalReported}) for variant {item.ProductVariantId} exceeds in-transit quantity ({item.QuantityInTransit}).");
                }

                receivedGood = reqItem.ReceivedQuantity;
                damaged = reqItem.DamagedQuantity;
                missing = reqItem.MissingQuantity;

                if (damaged > 0 || missing > 0)
                {
                    item.QuantityDamaged += damaged;
                    item.QuantityMissing += missing;
                    item.DiscrepancyReason = reqItem.DiscrepancyReason != DiscrepancyReason.None
                        ? reqItem.DiscrepancyReason
                        : (damaged > 0 ? DiscrepancyReason.DamagedInTransit : DiscrepancyReason.MissingInTransit);
                    item.DiscrepancyNotes = reqItem.DiscrepancyNotes;
                    hasAnyDiscrepancy = true;
                }
            }
            else
            {
                // Full good receipt of remaining in-transit stock
                receivedGood = item.QuantityInTransit;
            }

            item.QuantityReceived += receivedGood;
            item.QuantityInTransit -= (receivedGood + damaged + missing);

            // Increment destination branch stock ONLY for accepted good condition units
            if (receivedGood > 0)
            {
                var receiptBatchId = Guid.NewGuid();
                await StockInAsync(
                    transfer.DestinationBranchId,
                    item.ProductVariantId,
                    receivedGood,
                    StockTransactionType.BranchTransferIn,
                    transfer.DeliveryChallanNumber ?? transfer.TransferNumber,
                    userId,
                    $"Branch transfer receipt from source branch {transfer.SourceBranch?.Name ?? transfer.SourceBranchId.ToString()}",
                    sourceDocType: "StockTransferReceipt",
                    sourceDocId: receiptBatchId,
                    sourceDocNumber: $"{transfer.TransferNumber}-RCV",
                    cancellationToken: cancellationToken);
            }
        }

        if (!string.IsNullOrWhiteSpace(request?.Notes))
        {
            transfer.Notes = (transfer.Notes + " [Receipt Notes: " + request.Notes + "]").Trim();
        }

        if (hasAnyDiscrepancy || transfer.Items.Any(i => i.QuantityDamaged > 0 || i.QuantityMissing > 0))
        {
            transfer.HasDiscrepancy = true;
            if (transfer.DiscrepancyStatus == DiscrepancyStatus.None)
                transfer.DiscrepancyStatus = DiscrepancyStatus.PendingReview;
        }

        var remainingInTransit = transfer.Items.Sum(i => i.QuantityInTransit);
        if (remainingInTransit > 0)
        {
            transfer.Status = StockTransferStatus.PartiallyReceived;
        }
        else if (transfer.HasDiscrepancy)
        {
            transfer.Status = StockTransferStatus.ClosedWithDiscrepancy;
            transfer.ReceivedAt = DateTime.UtcNow;
            transfer.ReceivedByUserId = userId;
        }
        else
        {
            transfer.Status = StockTransferStatus.Received;
            transfer.ReceivedAt = DateTime.UtcNow;
            transfer.ReceivedByUserId = userId;
        }

        transfer.Version++;
        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> CancelStockTransferAsync(
        Guid transferId,
        string reason,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (transfer.Status == StockTransferStatus.Received || transfer.Status == StockTransferStatus.ClosedWithDiscrepancy)
        {
            throw new InvalidOperationException("Cannot cancel a completed transfer that has already been received at destination. Use a return transfer instead.");
        }

        if (transfer.Status == StockTransferStatus.Cancelled)
        {
            throw new InvalidOperationException("Transfer is already cancelled.");
        }

        // If transfer was already dispatched or partially received, revert remaining in-transit stock back to source branch
        if (transfer.Status == StockTransferStatus.Dispatched || transfer.Status == StockTransferStatus.PartiallyReceived)
        {
            foreach (var item in transfer.Items)
            {
                if (item.QuantityInTransit > 0)
                {
                    await StockInAsync(
                        transfer.SourceBranchId,
                        item.ProductVariantId,
                        item.QuantityInTransit,
                        StockTransactionType.TransferDispatchReversal,
                        transfer.DeliveryChallanNumber ?? transfer.TransferNumber,
                        userId,
                        $"Transfer cancellation return-to-source reversal: {reason}",
                        sourceDocType: "StockTransferReversal",
                        sourceDocId: transfer.Id,
                        sourceDocNumber: transfer.TransferNumber,
                        cancellationToken: cancellationToken);

                    item.QuantityInTransit = 0m;
                }
            }
        }

        transfer.Status = StockTransferStatus.Cancelled;
        transfer.CancelledAt = DateTime.UtcNow;
        transfer.CancelledByUserId = userId;
        transfer.CancellationReason = !string.IsNullOrWhiteSpace(reason) ? reason : "Transfer cancelled.";
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<StockTransferDto> ResolveTransferDiscrepancyAsync(
        Guid transferId,
        ResolveTransferDiscrepancyRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer {transferId} not found.");

        if (!transfer.HasDiscrepancy)
            throw new InvalidOperationException("Transfer has no reported discrepancies to resolve.");

        if (request.Action == DiscrepancyResolutionAction.RecoverGoods)
        {
            // Recovered items are credited to destination branch
            foreach (var item in transfer.Items.Where(i => (i.QuantityDamaged > 0 || i.QuantityMissing > 0) && !i.IsDiscrepancyResolved))
            {
                var recoveredQty = item.QuantityDamaged + item.QuantityMissing;
                if (recoveredQty > 0)
                {
                    await StockInAsync(
                        transfer.DestinationBranchId,
                        item.ProductVariantId,
                        recoveredQty,
                        StockTransactionType.TransferDiscrepancy,
                        transfer.DeliveryChallanNumber ?? transfer.TransferNumber,
                        userId,
                        $"Discrepancy recovered goods: {request.ResolutionNotes}",
                        sourceDocType: "StockTransferDiscrepancy",
                        sourceDocId: transfer.Id,
                        sourceDocNumber: transfer.TransferNumber,
                        cancellationToken: cancellationToken);
                }
                item.IsDiscrepancyResolved = true;
            }
            transfer.DiscrepancyStatus = DiscrepancyStatus.Resolved;
        }
        else if (request.Action == DiscrepancyResolutionAction.WriteOffAsLoss)
        {
            // Discrepancy loss write-off audited in ledger
            foreach (var item in transfer.Items.Where(i => i.QuantityDamaged > 0 || i.QuantityMissing > 0))
            {
                item.IsDiscrepancyResolved = true;
            }
            transfer.DiscrepancyStatus = DiscrepancyStatus.WrittenOff;
        }
        else
        {
            foreach (var item in transfer.Items.Where(i => i.QuantityDamaged > 0 || i.QuantityMissing > 0))
            {
                item.IsDiscrepancyResolved = true;
            }
            transfer.DiscrepancyStatus = DiscrepancyStatus.Resolved;
        }

        transfer.DiscrepancyResolutionNotes = request.ResolutionNotes;
        transfer.ResolvedByUserId = userId;
        transfer.ResolvedAt = DateTime.UtcNow;
        transfer.Version++;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockTransferByIdAsync(transferId, cancellationToken);
    }

    public async Task<List<StockTransferDto>> GetStockTransfersAsync(
        Guid? branchId = null,
        StockTransferStatus? status = null,
        TransferType? transferType = null,
        Guid? companyId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransfers
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.SourceBranchId == branchId.Value || t.DestinationBranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (transferType.HasValue)
            query = query.Where(t => t.TransferType == transferType.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(t => t.SourceCompanyId == companyId.Value || t.DestinationCompanyId == companyId.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransferDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransferDate <= toDate.Value);

        var list = await query.OrderByDescending(t => t.TransferDate).ToListAsync(cancellationToken);
        var companies = await _context.Companies.ToDictionaryAsync(c => c.Id, cancellationToken);

        return list.Select(t =>
        {
            var srcC = t.SourceCompanyId.HasValue && companies.TryGetValue(t.SourceCompanyId.Value, out var sc) ? sc : null;
            var dstC = t.DestinationCompanyId.HasValue && companies.TryGetValue(t.DestinationCompanyId.Value, out var dc) ? dc : null;
            return MapTransferDto(t, srcC, dstC);
        }).ToList();
    }

    public async Task<StockTransferDto> GetStockTransferByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var t = await _context.StockTransfers
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer with ID {id} not found.");

        Company? srcComp = null;
        if (t.SourceCompanyId.HasValue)
        {
            srcComp = await _context.Companies.FirstOrDefaultAsync(c => c.Id == t.SourceCompanyId.Value, cancellationToken);
        }

        Company? dstComp = null;
        if (t.DestinationCompanyId.HasValue)
        {
            dstComp = await _context.Companies.FirstOrDefaultAsync(c => c.Id == t.DestinationCompanyId.Value, cancellationToken);
        }

        var dto = MapTransferDto(t, srcComp, dstComp);

        // Populate available source stock for each item for UI clarity
        foreach (var itemDto in dto.Items)
        {
            var stock = await _context.BranchStocks
                .FirstOrDefaultAsync(s => s.BranchId == t.SourceBranchId && s.ProductVariantId == itemDto.ProductVariantId, cancellationToken);
            itemDto.AvailableSourceStock = stock != null ? (stock.CurrentStock - stock.AllocatedStock) : 0m;
        }

        return dto;
    }

    public async Task<StockTransferDocumentDto> GetStockTransferDocumentAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        var t = await _context.StockTransfers
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock transfer with ID {transferId} not found.");

        Company? srcComp = null;
        if (t.SourceCompanyId.HasValue)
        {
            srcComp = await _context.Companies.FirstOrDefaultAsync(c => c.Id == t.SourceCompanyId.Value, cancellationToken);
        }

        Company? dstComp = null;
        if (t.DestinationCompanyId.HasValue)
        {
            dstComp = await _context.Companies.FirstOrDefaultAsync(c => c.Id == t.DestinationCompanyId.Value, cancellationToken);
        }

        var doc = new StockTransferDocumentDto
        {
            TransferId = t.Id,
            TransferNumber = t.TransferNumber,
            DeliveryChallanNumber = t.DeliveryChallanNumber ?? t.TransferNumber,
            DocumentDate = t.TransferDate,
            TransferType = t.TransferType,
            DocumentTitle = t.TransferType == TransferType.SameCompany
                ? "DELIVERY CHALLAN / INTER-BRANCH STOCK TRANSFER"
                : "INTER-COMPANY TRANSFER CHALLAN (INTERNAL MOVEMENT)",
            RuleReference = "Goods Movement under Rule 55 of CGST Rules, 2017 (Movement not by way of supply)",
            StatutoryWarning = t.TransferType == TransferType.InterCompany
                ? "CROSS-GSTIN TRANSFER: Delivery challan issued under Rule 55 for transport movement only. Statutory cross-charge / tax invoice pending proprietor's GST accountant setup."
                : string.Empty,

            SenderCompanyName = srcComp?.TradeName ?? srcComp?.LegalName ?? "T.S. Tharun Paints",
            SenderGSTIN = srcComp?.GSTIN ?? string.Empty,
            SenderBranchName = t.SourceBranch?.Name ?? string.Empty,
            SenderBranchCode = t.SourceBranch?.BranchCode ?? string.Empty,
            SenderAddress = $"{t.SourceBranch?.AddressLine1} {t.SourceBranch?.AddressLine2} {t.SourceBranch?.City} {t.SourceBranch?.Pincode}".Trim(),
            SenderPhone = t.SourceBranch?.Phone,

            RecipientCompanyName = dstComp?.TradeName ?? dstComp?.LegalName ?? "UniTech Construction Chemicals",
            RecipientGSTIN = dstComp?.GSTIN ?? string.Empty,
            RecipientBranchName = t.DestinationBranch?.Name ?? string.Empty,
            RecipientBranchCode = t.DestinationBranch?.BranchCode ?? string.Empty,
            RecipientAddress = $"{t.DestinationBranch?.AddressLine1} {t.DestinationBranch?.AddressLine2} {t.DestinationBranch?.City} {t.DestinationBranch?.Pincode}".Trim(),
            RecipientPhone = t.DestinationBranch?.Phone,

            VehicleNumber = t.VehicleNumber,
            TransportMode = t.TransportMode,
            DriverName = t.DriverName,
            DriverPhone = t.DriverPhone,
            DispatchedAt = t.DispatchedAt,
            ReceivedAt = t.ReceivedAt,
            Status = t.Status.ToString(),
            Notes = t.Notes,

            DeclarationText = t.TransferType == TransferType.SameCompany
                ? "Certified that this goods movement is an internal stock transfer between branches of the same business entity (same GSTIN) and is not a supply for sale. No GST is payable on this internal movement under Rule 55 of CGST Rules, 2017."
                : "Certified that this goods movement is an internal stock transfer between business entities of the same proprietor for transport purposes under Rule 55 of CGST Rules, 2017. Statutory cross-charge/invoice pending statutory configuration."
        };

        int sno = 1;
        foreach (var item in t.Items)
        {
            var qty = item.QuantityDispatched > 0 ? item.QuantityDispatched : item.QuantityRequested;
            var rate = item.UnitCost > 0 ? item.UnitCost : (item.ProductVariant?.PurchasePrice ?? 0m);
            var amount = qty * rate;

            doc.Lines.Add(new StockTransferDocumentLineDto
            {
                SNo = sno++,
                ProductName = item.ProductVariant?.Product?.Name ?? string.Empty,
                VariantName = item.ProductVariant?.VariantName ?? string.Empty,
                SKU = item.ProductVariant?.SKU ?? string.Empty,
                HsnCode = item.ProductVariant?.Product?.HsnCode,
                UnitName = item.ProductVariant?.Unit?.Name ?? "Units",
                Quantity = qty,
                Rate = rate,
                Amount = amount
            });
        }

        doc.TotalQuantity = doc.Lines.Sum(l => l.Quantity);
        doc.TotalValue = doc.Lines.Sum(l => l.Amount);

        return doc;
    }

    public async Task<List<InTransitItemReportDto>> GetInTransitReportAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransfers
            .Include(t => t.SourceBranch)
                .ThenInclude(b => b.Company)
            .Include(t => t.DestinationBranch)
                .ThenInclude(b => b.Company)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Unit)
            .Where(t => t.Status == StockTransferStatus.Dispatched || t.Status == StockTransferStatus.PartiallyReceived)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.SourceBranchId == branchId.Value || t.DestinationBranchId == branchId.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(t => t.SourceCompanyId == companyId.Value || t.DestinationCompanyId == companyId.Value);

        var transfers = await query.ToListAsync(cancellationToken);
        var report = new List<InTransitItemReportDto>();

        foreach (var t in transfers)
        {
            var daysInTransit = (int)(DateTime.UtcNow - (t.DispatchedAt ?? t.TransferDate)).TotalDays;
            foreach (var item in t.Items.Where(i => i.QuantityInTransit > 0))
            {
                report.Add(new InTransitItemReportDto
                {
                    TransferId = t.Id,
                    TransferNumber = t.TransferNumber,
                    DeliveryChallanNumber = t.DeliveryChallanNumber ?? t.TransferNumber,
                    DispatchedAt = t.DispatchedAt ?? t.TransferDate,
                    SourceBranchName = t.SourceBranch?.Name ?? string.Empty,
                    SourceBranchCode = t.SourceBranch?.BranchCode ?? string.Empty,
                    DestinationBranchName = t.DestinationBranch?.Name ?? string.Empty,
                    DestinationBranchCode = t.DestinationBranch?.BranchCode ?? string.Empty,
                    CompanyName = t.SourceBranch?.Company?.TradeName ?? t.SourceBranch?.Company?.LegalName ?? string.Empty,
                    TransferType = t.TransferType,
                    ProductVariantId = item.ProductVariantId,
                    ProductName = item.ProductVariant?.Product?.Name ?? string.Empty,
                    SKU = item.ProductVariant?.SKU ?? string.Empty,
                    UnitName = item.ProductVariant?.Unit?.Name ?? "Units",
                    QuantityDispatched = item.QuantityDispatched,
                    QuantityInTransit = item.QuantityInTransit,
                    EstimatedValue = item.QuantityInTransit * item.UnitCost,
                    DaysInTransit = daysInTransit
                });
            }
        }

        return report.OrderByDescending(r => r.DispatchedAt).ToList();
    }

    public async Task<List<TransferDiscrepancyReportDto>> GetTransferDiscrepancyReportAsync(
        Guid? companyId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockTransfers
            .Include(t => t.SourceBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .Where(t => t.HasDiscrepancy || t.Items.Any(i => i.QuantityDamaged > 0 || i.QuantityMissing > 0))
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(t => t.SourceBranchId == branchId.Value || t.DestinationBranchId == branchId.Value);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(t => t.SourceCompanyId == companyId.Value || t.DestinationCompanyId == companyId.Value);

        var transfers = await query.ToListAsync(cancellationToken);
        var report = new List<TransferDiscrepancyReportDto>();

        foreach (var t in transfers)
        {
            foreach (var item in t.Items.Where(i => i.QuantityDamaged > 0 || i.QuantityMissing > 0))
            {
                var discrepancyQty = item.QuantityDamaged + item.QuantityMissing;
                report.Add(new TransferDiscrepancyReportDto
                {
                    TransferId = t.Id,
                    TransferNumber = t.TransferNumber,
                    TransferDate = t.TransferDate,
                    SourceBranchName = t.SourceBranch?.Name ?? string.Empty,
                    DestinationBranchName = t.DestinationBranch?.Name ?? string.Empty,
                    ProductVariantId = item.ProductVariantId,
                    ProductName = item.ProductVariant?.Product?.Name ?? string.Empty,
                    SKU = item.ProductVariant?.SKU ?? string.Empty,
                    QuantityDispatched = item.QuantityDispatched,
                    QuantityReceived = item.QuantityReceived,
                    QuantityDamaged = item.QuantityDamaged,
                    QuantityMissing = item.QuantityMissing,
                    DiscrepancyReason = item.DiscrepancyReason,
                    DiscrepancyNotes = item.DiscrepancyNotes,
                    DiscrepancyStatus = t.DiscrepancyStatus,
                    DiscrepancyLossValue = discrepancyQty * item.UnitCost
                });
            }
        }

        return report.OrderByDescending(r => r.TransferDate).ToList();
    }

    private static StockTransferDto MapTransferDto(StockTransfer t, Company? srcCompany = null, Company? dstCompany = null)
    {
        srcCompany ??= t.SourceCompany ?? t.SourceBranch?.Company;
        dstCompany ??= t.DestinationCompany ?? t.DestinationBranch?.Company;

        var items = t.Items.Select(i => new StockTransferItemDto
        {
            Id = i.Id,
            ProductVariantId = i.ProductVariantId,
            ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
            VariantName = i.ProductVariant?.VariantName ?? string.Empty,
            SKU = i.ProductVariant?.SKU ?? string.Empty,
            Barcode = i.ProductVariant?.PrimaryBarcode,
            UnitName = i.ProductVariant?.Unit?.Name ?? "Units",
            QuantityRequested = i.QuantityRequested,
            QuantityDispatched = i.QuantityDispatched,
            QuantityReceived = i.QuantityReceived,
            QuantityInTransit = i.QuantityInTransit,
            QuantityDamaged = i.QuantityDamaged,
            QuantityMissing = i.QuantityMissing,
            UnitCost = i.UnitCost,
            LineValue = i.QuantityDispatched * i.UnitCost,
            DiscrepancyReason = i.DiscrepancyReason,
            DiscrepancyNotes = i.DiscrepancyNotes,
            IsDiscrepancyResolved = i.IsDiscrepancyResolved
        }).ToList();

        return new StockTransferDto
        {
            Id = t.Id,
            SourceBranchId = t.SourceBranchId,
            SourceBranchName = t.SourceBranch?.Name ?? string.Empty,
            SourceBranchCode = t.SourceBranch?.BranchCode ?? string.Empty,
            SourceCompanyId = t.SourceCompanyId ?? t.SourceBranch?.CompanyId,
            SourceCompanyName = srcCompany?.TradeName ?? srcCompany?.LegalName ?? string.Empty,
            SourceCompanyGstin = srcCompany?.GSTIN ?? string.Empty,

            DestinationBranchId = t.DestinationBranchId,
            DestinationBranchName = t.DestinationBranch?.Name ?? string.Empty,
            DestinationBranchCode = t.DestinationBranch?.BranchCode ?? string.Empty,
            DestinationCompanyId = t.DestinationCompanyId ?? t.DestinationBranch?.CompanyId,
            DestinationCompanyName = dstCompany?.TradeName ?? dstCompany?.LegalName ?? string.Empty,
            DestinationCompanyGstin = dstCompany?.GSTIN ?? string.Empty,

            TransferType = t.TransferType,
            TransferNumber = t.TransferNumber,
            DeliveryChallanNumber = t.DeliveryChallanNumber,
            TransferDate = t.TransferDate,
            Status = t.Status,

            RequestedAt = t.RequestedAt,
            RequestedByUserId = t.RequestedByUserId,
            ApprovedAt = t.ApprovedAt,
            ApprovedByUserId = t.ApprovedByUserId,
            RejectedAt = t.RejectedAt,
            RejectedByUserId = t.RejectedByUserId,
            RejectionReason = t.RejectionReason,
            DispatchedAt = t.DispatchedAt,
            DispatchedByUserId = t.DispatchedByUserId,
            VehicleNumber = t.VehicleNumber,
            TransportMode = t.TransportMode,
            DriverName = t.DriverName,
            DriverPhone = t.DriverPhone,
            ReceivedAt = t.ReceivedAt,
            ReceivedByUserId = t.ReceivedByUserId,

            HasDiscrepancy = t.HasDiscrepancy,
            DiscrepancyStatus = t.DiscrepancyStatus,
            DiscrepancyResolutionNotes = t.DiscrepancyResolutionNotes,
            ResolvedByUserId = t.ResolvedByUserId,
            ResolvedAt = t.ResolvedAt,

            CancelledAt = t.CancelledAt,
            CancelledByUserId = t.CancelledByUserId,
            CancellationReason = t.CancellationReason,

            IsInterCompanyStatutoryPosted = t.IsInterCompanyStatutoryPosted,
            InterCompanyBlockReason = t.InterCompanyBlockReason,

            Notes = t.Notes,

            TotalQuantityRequested = items.Sum(i => i.QuantityRequested),
            TotalQuantityDispatched = items.Sum(i => i.QuantityDispatched),
            TotalQuantityReceived = items.Sum(i => i.QuantityReceived),
            TotalQuantityInTransit = items.Sum(i => i.QuantityInTransit),
            TotalQuantityDiscrepancy = items.Sum(i => i.QuantityDamaged + i.QuantityMissing),
            TotalTransferValue = items.Sum(i => i.LineValue),

            Items = items
        };
    }

    public async Task<StockCountDto> CreateStockCountAsync(
        CreateStockCountRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var count = await _context.StockCounts.CountAsync(cancellationToken);
        var countNumber = $"CNT-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var stockCount = new StockCount
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            CountNumber = countNumber,
            CountDate = DateTime.UtcNow,
            Status = StockCountStatus.Completed,
            CompletedAt = DateTime.UtcNow,
            CompletedByUserId = userId,
            Notes = request.Notes
        };

        foreach (var item in request.Items)
        {
            var branchStock = await _context.BranchStocks
                .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.ProductVariantId == item.ProductVariantId, cancellationToken);

            var systemStock = branchStock?.CurrentStock ?? 0m;

            stockCount.Items.Add(new StockCountItem
            {
                TenantId = tenantId,
                ProductVariantId = item.ProductVariantId,
                SystemStock = systemStock,
                PhysicalStock = item.PhysicalStock,
                IsReconciled = false
            });
        }

        await _context.StockCounts.AddAsync(stockCount, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetStockCountByIdAsync(stockCount.Id, cancellationToken);
    }

    public async Task<List<StockCountDto>> GetStockCountsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockCounts
            .Include(c => c.Branch)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(c => c.BranchId == branchId.Value);

        var list = await query.OrderByDescending(c => c.CountDate).ToListAsync(cancellationToken);

        return list.Select(c => new StockCountDto
        {
            Id = c.Id,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name ?? string.Empty,
            CountNumber = c.CountNumber,
            CountDate = c.CountDate,
            Status = c.Status,
            StatusName = c.Status.ToString(),
            Notes = c.Notes,
            Items = c.Items.Select(i => new StockCountItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                SystemStock = i.SystemStock,
                PhysicalStock = i.PhysicalStock,
                Discrepancy = i.Discrepancy,
                IsReconciled = i.IsReconciled
            }).ToList()
        }).ToList();
    }

    public async Task<StockCountDto> ReconcileStockCountAsync(
        Guid countId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var count = await _context.StockCounts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == countId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock count {countId} not found.");

        foreach (var item in count.Items.Where(i => !i.IsReconciled && i.Discrepancy != 0))
        {
            if (item.Discrepancy > 0)
            {
                await StockInAsync(
                    count.BranchId,
                    item.ProductVariantId,
                    item.Discrepancy,
                    StockTransactionType.StockAdjustmentPlus,
                    count.CountNumber,
                    userId,
                    "Physical stock count surplus reconciliation",
                    sourceDocType: "StockCount",
                    sourceDocId: count.Id,
                    sourceDocNumber: count.CountNumber,
                    cancellationToken: cancellationToken);
            }
            else
            {
                await StockOutAsync(
                    count.BranchId,
                    item.ProductVariantId,
                    Math.Abs(item.Discrepancy),
                    StockTransactionType.StockAdjustmentMinus,
                    count.CountNumber,
                    userId,
                    "Physical stock count shortage reconciliation",
                    sourceDocType: "StockCount",
                    sourceDocId: count.Id,
                    sourceDocNumber: count.CountNumber,
                    cancellationToken: cancellationToken);
            }

            item.IsReconciled = true;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await GetStockCountByIdAsync(countId, cancellationToken);
    }

    private async Task<StockCountDto> GetStockCountByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var c = await _context.StockCounts
            .Include(c => c.Branch)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstAsync(c => c.Id == id, cancellationToken);

        return new StockCountDto
        {
            Id = c.Id,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name ?? string.Empty,
            CountNumber = c.CountNumber,
            CountDate = c.CountDate,
            Status = c.Status,
            StatusName = c.Status.ToString(),
            Notes = c.Notes,
            Items = c.Items.Select(i => new StockCountItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                SystemStock = i.SystemStock,
                PhysicalStock = i.PhysicalStock,
                Discrepancy = i.Discrepancy,
                IsReconciled = i.IsReconciled
            }).ToList()
        };
    }

    public async Task<List<StockAlertDto>> GetStockAlertsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BranchStocks
            .Include(s => s.Branch)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product)
            .Where(s => s.ProductVariant != null && s.ProductVariant.IsActive && !s.ProductVariant.IsDeleted
                && s.ProductVariant.Product != null && s.ProductVariant.Product.IsActive && !s.ProductVariant.Product.IsDeleted);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == branchId.Value);

        var list = await query.ToListAsync(cancellationToken);

        var alerts = new List<StockAlertDto>();
        foreach (var s in list)
        {
            var minLevel = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);
            if (s.CurrentStock <= 0)
            {
                alerts.Add(new StockAlertDto
                {
                    Id = s.Id,
                    BranchId = s.BranchId,
                    BranchName = s.Branch?.Name ?? string.Empty,
                    ProductVariantId = s.ProductVariantId,
                    ProductName = s.ProductVariant?.Product?.Name ?? string.Empty,
                    SKU = s.ProductVariant?.SKU ?? string.Empty,
                    AlertType = StockAlertType.OutOfStock,
                    AlertTypeName = "Out of Stock",
                    CurrentStock = s.CurrentStock,
                    ThresholdStock = minLevel,
                    IsResolved = false
                });
            }
            else if (s.CurrentStock <= minLevel)
            {
                alerts.Add(new StockAlertDto
                {
                    Id = s.Id,
                    BranchId = s.BranchId,
                    BranchName = s.Branch?.Name ?? string.Empty,
                    ProductVariantId = s.ProductVariantId,
                    ProductName = s.ProductVariant?.Product?.Name ?? string.Empty,
                    SKU = s.ProductVariant?.SKU ?? string.Empty,
                    AlertType = StockAlertType.LowStock,
                    AlertTypeName = "Low Stock Warning",
                    CurrentStock = s.CurrentStock,
                    ThresholdStock = minLevel,
                    IsResolved = false
                });
            }
        }

        return alerts.OrderBy(a => a.CurrentStock).ToList();
    }
}
