using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

/// <summary>
/// Service interface for Product and Catalogue business operations.
/// </summary>
public interface IProductService
{
    Task<(List<ProductListItemDto> Items, int TotalCount)> GetProductsAsync(
        string? search,
        Guid? categoryId,
        Guid? brandId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<ProductLookupDto>> LookupProductsAsync(
        string? query,
        Guid? branchId,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);

    Task<ProductDetailDto> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default);
}
