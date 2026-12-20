using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;

namespace AdityaPos.Core.Interfaces.Repositories;

/// <summary>
/// Repository interface for Catalogue and Product operations.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    Task<(List<ProductListItemDto> Items, int TotalCount)> GetPagedProductsAsync(
        string? search,
        Guid? categoryId,
        Guid? brandId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> GetProductDetailByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<ProductLookupDto>> LookupProductsAsync(
        string? query,
        Guid? branchId,
        CancellationToken cancellationToken = default);

    Task<bool> ProductCodeExistsAsync(string code, CancellationToken cancellationToken = default);

    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default);

    Task<Guid?> GetDefaultUnitIdAsync(CancellationToken cancellationToken = default);

    Task AddVariantAsync(ProductVariant variant, CancellationToken cancellationToken = default);

    Task AddBarcodeAsync(ProductBarcode barcode, CancellationToken cancellationToken = default);

    Task<Product?> GetProductWithVariantsForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
