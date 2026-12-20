using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Interfaces;
using AdityaPos.Core.Interfaces.Repositories;

namespace AdityaPos.Infrastructure.Services;

/// <summary>
/// Service implementation for Product catalogue and fast billing search operations.
/// </summary>
public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public ProductService(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    }

    public async Task<(List<ProductListItemDto> Items, int TotalCount)> GetProductsAsync(
        string? search,
        Guid? categoryId,
        Guid? brandId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _productRepository.GetPagedProductsAsync(search, categoryId, brandId, page, pageSize, cancellationToken);
    }

    public async Task<ProductDetailDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _productRepository.GetProductDetailByIdAsync(id, cancellationToken);
    }

    public async Task<List<ProductLookupDto>> LookupProductsAsync(
        string? query,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        return await _productRepository.LookupProductsAsync(query, branchId, cancellationToken);
    }

    public async Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue)
            throw new InvalidOperationException("No active tenant context found.");

        var productCode = string.IsNullOrWhiteSpace(request.Code)
            ? $"PRD-{Guid.NewGuid().ToString()[..8].ToUpper()}"
            : request.Code.ToUpper();

        if (await _productRepository.ProductCodeExistsAsync(productCode, cancellationToken))
        {
            throw new ArgumentException($"Product code '{productCode}' already exists.");
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var product = new Product
            {
                TenantId = tenantId.Value,
                CategoryId = request.CategoryId,
                SubCategoryId = request.SubCategoryId,
                BrandId = request.BrandId,
                Name = request.Name.Trim(),
                AliasName = string.IsNullOrWhiteSpace(request.AliasName) ? null : request.AliasName.Trim(),
                Code = productCode,
                Description = request.Description,
                HsnCode = request.HsnCode,
                IsActive = true
            };

            await _productRepository.AddAsync(product, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Default variant if none supplied
            var defaultUnitId = await _productRepository.GetDefaultUnitIdAsync(cancellationToken);
            var variantRequests = request.Variants.Any()
                ? request.Variants
                : new List<CreateVariantRequest>
                {
                    new()
                    {
                        VariantName = "Standard",
                        UnitId = defaultUnitId ?? Guid.Empty,
                        SellingPrice = 0,
                        MRP = 0
                    }
                };

            int variantIndex = 1;
            foreach (var vr in variantRequests)
            {
                var sku = string.IsNullOrWhiteSpace(vr.SKU)
                    ? $"{product.Code}-V{variantIndex++}"
                    : vr.SKU.ToUpper();

                if (await _productRepository.SkuExistsAsync(sku, cancellationToken))
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    throw new ArgumentException($"SKU '{sku}' already exists.");
                }

                var variant = new ProductVariant
                {
                    TenantId = tenantId.Value,
                    ProductId = product.Id,
                    VariantName = vr.VariantName,
                    SKU = sku,
                    PrimaryBarcode = vr.PrimaryBarcode,
                    UnitId = vr.UnitId,
                    TaxRateId = vr.TaxRateId,
                    Size = vr.Size,
                    Colour = vr.Colour,
                    Model = vr.Model,
                    PurchasePrice = vr.PurchasePrice,
                    SellingPrice = vr.SellingPrice,
                    MRP = vr.MRP,
                    WholesalePrice = vr.WholesalePrice,
                    ReorderLevel = vr.ReorderLevel,
                    IsActive = true
                };

                await _productRepository.AddVariantAsync(variant, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(vr.PrimaryBarcode))
                {
                    await _productRepository.AddBarcodeAsync(new ProductBarcode
                    {
                        TenantId = tenantId.Value,
                        ProductVariantId = variant.Id,
                        Barcode = vr.PrimaryBarcode,
                        BarcodeType = "EAN13",
                        IsPrimary = true
                    }, cancellationToken);
                }

                foreach (var addBarcode in vr.AdditionalBarcodes.Where(b => !string.IsNullOrWhiteSpace(b)))
                {
                    await _productRepository.AddBarcodeAsync(new ProductBarcode
                    {
                        TenantId = tenantId.Value,
                        ProductVariantId = variant.Id,
                        Barcode = addBarcode,
                        BarcodeType = "CODE128",
                        IsPrimary = false
                    }, cancellationToken);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var created = await _productRepository.GetProductDetailByIdAsync(product.Id, cancellationToken);
            return created ?? new ProductDetailDto
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                BrandId = product.BrandId,
                Name = product.Name,
                AliasName = product.AliasName,
                Code = product.Code,
                HsnCode = product.HsnCode,
                IsActive = true
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ProductDetailDto> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue)
            throw new InvalidOperationException("No active tenant context found.");

        var product = await _productRepository.GetProductWithVariantsForUpdateAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Product {id} not found.");

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Product name is required.");

        var newCode = string.IsNullOrWhiteSpace(request.Code) ? product.Code : request.Code.Trim().ToUpperInvariant();
        if (!string.Equals(newCode, product.Code, StringComparison.OrdinalIgnoreCase) &&
            await _productRepository.ProductCodeExistsAsync(newCode, cancellationToken))
        {
            throw new ArgumentException($"Product code '{newCode}' already exists.");
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            product.CategoryId = request.CategoryId;
            product.SubCategoryId = request.SubCategoryId;
            product.BrandId = request.BrandId;
            product.Name = request.Name.Trim();
            product.AliasName = string.IsNullOrWhiteSpace(request.AliasName) ? null : request.AliasName.Trim();
            product.Code = newCode;
            product.Description = request.Description;
            product.HsnCode = string.IsNullOrWhiteSpace(request.HsnCode) ? null : request.HsnCode.Trim();
            product.IsActive = request.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            var existingVariantsById = product.Variants.ToDictionary(v => v.Id);
            var variantIndex = product.Variants.Count + 1;

            foreach (var vr in request.Variants)
            {
                if (vr.Id.HasValue && existingVariantsById.TryGetValue(vr.Id.Value, out var existing))
                {
                    var desiredSku = string.IsNullOrWhiteSpace(vr.SKU) ? existing.SKU : vr.SKU.Trim().ToUpperInvariant();
                    if (!string.Equals(desiredSku, existing.SKU, StringComparison.OrdinalIgnoreCase) &&
                        await _productRepository.SkuExistsAsync(desiredSku, cancellationToken))
                    {
                        throw new ArgumentException($"SKU '{desiredSku}' already exists.");
                    }

                    existing.VariantName = vr.VariantName.Trim();
                    existing.SKU = desiredSku;
                    existing.PrimaryBarcode = string.IsNullOrWhiteSpace(vr.PrimaryBarcode) ? null : vr.PrimaryBarcode.Trim();
                    existing.UnitId = vr.UnitId;
                    existing.TaxRateId = vr.TaxRateId;
                    existing.Size = vr.Size;
                    existing.Colour = vr.Colour;
                    existing.Model = vr.Model;
                    existing.PurchasePrice = vr.PurchasePrice;
                    existing.SellingPrice = vr.SellingPrice;
                    existing.MRP = vr.MRP;
                    existing.WholesalePrice = vr.WholesalePrice;
                    existing.ReorderLevel = vr.ReorderLevel;
                    existing.IsActive = vr.IsActive;
                    existing.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    var sku = string.IsNullOrWhiteSpace(vr.SKU)
                        ? $"{product.Code}-V{variantIndex++}"
                        : vr.SKU.Trim().ToUpperInvariant();

                    if (await _productRepository.SkuExistsAsync(sku, cancellationToken))
                    {
                        sku = $"{sku}-{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";
                    }

                    var newVariant = new ProductVariant
                    {
                        TenantId = tenantId.Value,
                        ProductId = product.Id,
                        VariantName = vr.VariantName.Trim(),
                        SKU = sku,
                        PrimaryBarcode = string.IsNullOrWhiteSpace(vr.PrimaryBarcode) ? null : vr.PrimaryBarcode.Trim(),
                        UnitId = vr.UnitId,
                        TaxRateId = vr.TaxRateId,
                        Size = vr.Size,
                        Colour = vr.Colour,
                        Model = vr.Model,
                        PurchasePrice = vr.PurchasePrice,
                        SellingPrice = vr.SellingPrice,
                        MRP = vr.MRP,
                        WholesalePrice = vr.WholesalePrice,
                        ReorderLevel = vr.ReorderLevel,
                        IsActive = true
                    };
                    await _productRepository.AddVariantAsync(newVariant, cancellationToken);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return (await _productRepository.GetProductDetailByIdAsync(product.Id, cancellationToken))!;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetProductWithVariantsForUpdateAsync(id, cancellationToken);
        if (product == null) return false;

        product.IsActive = false;
        product.IsDeleted = true;
        product.UpdatedAt = DateTime.UtcNow;
        foreach (var v in product.Variants)
        {
            v.IsActive = false;
            v.IsDeleted = true;
            v.UpdatedAt = DateTime.UtcNow;
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
