using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Repositories;

/// <summary>
/// Product and Catalogue repository implementation with optimized queries and eager loading.
/// </summary>
public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<(List<ProductListItemDto> Items, int TotalCount)> GetPagedProductsAsync(
        string? search,
        Guid? categoryId,
        Guid? brandId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive && !p.IsDeleted);

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(p => p.BrandId == brandId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.AliasName != null && p.AliasName.ToLower().Contains(term)) ||
                p.Code.ToLower().Contains(term) ||
                p.Variants.Any(v => v.SKU.ToLower().Contains(term) || (v.PrimaryBarcode != null && v.PrimaryBarcode.Contains(term))));
        }

        var total = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                AliasName = p.AliasName,
                Code = p.Code,
                CategoryName = p.Category != null ? p.Category.Name : "",
                BrandName = p.Brand != null ? p.Brand.Name : null,
                HsnCode = p.HsnCode,
                VariantsCount = p.Variants.Count,
                MinSellingPrice = p.Variants.Select(v => (decimal?)v.SellingPrice).Min() ?? 0m,
                MaxSellingPrice = p.Variants.Select(v => (decimal?)v.SellingPrice).Max() ?? 0m,
                IsActive = p.IsActive
            })
            .ToListAsync(cancellationToken);

        return (products, total);
    }

    public async Task<ProductDetailDto?> GetProductDetailByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.SubCategory)
            .Include(p => p.Brand)
            .Include(p => p.Variants)
                .ThenInclude(v => v.Unit)
            .Include(p => p.Variants)
                .ThenInclude(v => v.TaxRate)
            .Include(p => p.Variants)
                .ThenInclude(v => v.Barcodes)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null) return null;

        return new ProductDetailDto
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? "",
            SubCategoryId = product.SubCategoryId,
            SubCategoryName = product.SubCategory?.Name,
            BrandId = product.BrandId,
            BrandName = product.Brand?.Name,
            Name = product.Name,
            AliasName = product.AliasName,
            Code = product.Code,
            Description = product.Description,
            HsnCode = product.HsnCode,
            IsActive = product.IsActive,
            Variants = product.Variants.Select(v => new VariantDetailDto
            {
                Id = v.Id,
                ProductId = v.ProductId,
                VariantName = v.VariantName,
                SKU = v.SKU,
                PrimaryBarcode = v.PrimaryBarcode,
                UnitId = v.UnitId,
                UnitName = v.Unit?.Name ?? "",
                UnitSymbol = v.Unit?.Symbol ?? "",
                AllowDecimals = v.Unit?.AllowDecimals ?? false,
                TaxRateId = v.TaxRateId,
                TaxRatePercentage = v.TaxRate?.RatePercentage ?? 0,
                Size = v.Size,
                Colour = v.Colour,
                Model = v.Model,
                PurchasePrice = v.PurchasePrice,
                SellingPrice = v.SellingPrice,
                MRP = v.MRP,
                WholesalePrice = v.WholesalePrice,
                ReorderLevel = v.ReorderLevel,
                IsActive = v.IsActive,
                Barcodes = v.Barcodes.Select(b => b.Barcode).ToList()
            }).ToList()
        };
    }

    public async Task<List<ProductLookupDto>> LookupProductsAsync(
        string? query,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<ProductLookupDto>();
        }

        var term = query.Trim();
        var lowerTerm = term.ToLower();

        // 1. Exact Barcode Match (Instant POS scan via indexed PrimaryBarcode or Barcodes)
        var exactBarcodeMatch = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
                .ThenInclude(p => p!.Category)
            .Include(v => v.Product)
                .ThenInclude(p => p!.Brand)
            .Include(v => v.Unit)
            .Include(v => v.TaxRate)
            .Include(v => v.Barcodes)
            .Where(v => v.IsActive && !v.IsDeleted && v.Product != null && v.Product.IsActive && !v.Product.IsDeleted &&
                (v.PrimaryBarcode == term || v.Barcodes.Any(b => b.Barcode == term)))
            .FirstOrDefaultAsync(cancellationToken);

        if (exactBarcodeMatch != null && exactBarcodeMatch.Product != null)
        {
            var stockQty = await _context.BranchStocks
                .AsNoTracking()
                .Where(bs => bs.ProductVariantId == exactBarcodeMatch.Id && (!branchId.HasValue || branchId.Value == Guid.Empty || bs.BranchId == branchId.Value))
                .SumAsync(bs => bs.CurrentStock, cancellationToken);

            return new List<ProductLookupDto>
            {
                new()
                {
                    ProductId = exactBarcodeMatch.ProductId,
                    VariantId = exactBarcodeMatch.Id,
                    ProductName = exactBarcodeMatch.Product.Name,
                    AliasName = exactBarcodeMatch.Product.AliasName,
                    VariantName = exactBarcodeMatch.VariantName,
                    SKU = exactBarcodeMatch.SKU,
                    Barcode = exactBarcodeMatch.PrimaryBarcode,
                    CategoryName = exactBarcodeMatch.Product.Category?.Name ?? "",
                    BrandName = exactBarcodeMatch.Product.Brand?.Name,
                    UnitSymbol = exactBarcodeMatch.Unit?.Symbol ?? "pc",
                    AllowDecimals = exactBarcodeMatch.Unit?.AllowDecimals ?? false,
                    DecimalPlaces = exactBarcodeMatch.Unit?.DecimalPlaces ?? 2,
                    SellingPrice = exactBarcodeMatch.SellingPrice,
                    MRP = exactBarcodeMatch.MRP,
                    TaxRatePercentage = exactBarcodeMatch.TaxRate?.RatePercentage ?? 0,
                    HsnCode = exactBarcodeMatch.Product.HsnCode,
                    CurrentStock = stockQty
                }
            };
        }

        // 2. Search by SKU, Name, Variant, Brand, or Category (Projected without entity tracking)
        var results = await _context.ProductVariants
            .AsNoTracking()
            .Where(v =>
                v.IsActive && !v.IsDeleted &&
                v.Product != null && v.Product.IsActive && !v.Product.IsDeleted &&
                (v.SKU.ToLower().Contains(lowerTerm) ||
                v.Product.Name.ToLower().Contains(lowerTerm) ||
                (v.Product.AliasName != null && v.Product.AliasName.ToLower().Contains(lowerTerm)) ||
                v.Product.Code.ToLower().Contains(lowerTerm) ||
                v.VariantName.ToLower().Contains(lowerTerm) ||
                (v.Product.Brand != null && v.Product.Brand.Name.ToLower().Contains(lowerTerm)) ||
                (v.Product.Category != null && v.Product.Category.Name.ToLower().Contains(lowerTerm)) ||
                (v.PrimaryBarcode != null && v.PrimaryBarcode.Contains(lowerTerm))))
            .Take(30)
            .Select(v => new ProductLookupDto
            {
                ProductId = v.ProductId,
                VariantId = v.Id,
                ProductName = v.Product != null ? v.Product.Name : "",
                AliasName = v.Product != null ? v.Product.AliasName : null,
                VariantName = v.VariantName,
                SKU = v.SKU,
                Barcode = v.PrimaryBarcode,
                CategoryName = v.Product != null && v.Product.Category != null ? v.Product.Category.Name : "",
                BrandName = v.Product != null && v.Product.Brand != null ? v.Product.Brand.Name : null,
                UnitSymbol = v.Unit != null ? v.Unit.Symbol : "pc",
                AllowDecimals = v.Unit != null && v.Unit.AllowDecimals,
                DecimalPlaces = v.Unit != null ? v.Unit.DecimalPlaces : 2,
                SellingPrice = v.SellingPrice,
                MRP = v.MRP,
                TaxRatePercentage = v.TaxRate != null ? v.TaxRate.RatePercentage : 0,
                HsnCode = v.Product != null ? v.Product.HsnCode : null
            })
            .ToListAsync(cancellationToken);

        if (results.Count > 0)
        {
            var variantIds = results.Select(r => r.VariantId).ToList();
            var stockQuery = _context.BranchStocks
                .AsNoTracking()
                .Where(bs => variantIds.Contains(bs.ProductVariantId));

            if (branchId.HasValue && branchId.Value != Guid.Empty)
            {
                stockQuery = stockQuery.Where(bs => bs.BranchId == branchId.Value);
            }

            var stockMap = await stockQuery
                .GroupBy(bs => bs.ProductVariantId)
                .Select(g => new { VariantId = g.Key, TotalStock = g.Sum(x => x.CurrentStock) })
                .ToDictionaryAsync(x => x.VariantId, x => x.TotalStock, cancellationToken);

            foreach (var r in results)
            {
                if (stockMap.TryGetValue(r.VariantId, out var qty))
                {
                    r.CurrentStock = qty;
                }
            }
        }

        return results;
    }

    public async Task<bool> ProductCodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Products.AnyAsync(p => p.Code == code, cancellationToken);
    }

    public async Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default)
    {
        return await _context.ProductVariants.AnyAsync(v => v.SKU == sku, cancellationToken);
    }

    public async Task<Guid?> GetDefaultUnitIdAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Units.Select(u => (Guid?)u.Id).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddVariantAsync(ProductVariant variant, CancellationToken cancellationToken = default)
    {
        await _context.ProductVariants.AddAsync(variant, cancellationToken);
    }

    public async Task AddBarcodeAsync(ProductBarcode barcode, CancellationToken cancellationToken = default)
    {
        await _context.ProductBarcodes.AddAsync(barcode, cancellationToken);
    }

    public async Task<Product?> GetProductWithVariantsForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Include(p => p.Variants)
                .ThenInclude(v => v.Barcodes)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
