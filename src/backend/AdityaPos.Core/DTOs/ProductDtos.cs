namespace AdityaPos.Core.DTOs;

public class CategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int ProductsCount { get; set; }
    public List<SubCategoryDto> SubCategories { get; set; } = new();
}

public class CreateCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class SubCategoryDto
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class CreateSubCategoryRequest
{
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class BrandDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int ProductsCount { get; set; }
}

public class CreateBrandRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UnitDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public bool AllowDecimals { get; set; }
    public int DecimalPlaces { get; set; }
    public bool IsActive { get; set; }
}

public class CreateUnitRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public bool AllowDecimals { get; set; } = false;
    public int DecimalPlaces { get; set; } = 2;
}

public class TaxRateDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal RatePercentage { get; set; }
    public decimal CgstRate { get; set; }
    public decimal SgstRate { get; set; }
    public decimal IgstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; }
}

public class CreateTaxRateRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal RatePercentage { get; set; }
    public string? HsnCode { get; set; }
}

public class ProductListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string Code { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? BrandName { get; set; }
    public string? HsnCode { get; set; }
    public int VariantsCount { get; set; }
    public decimal MinSellingPrice { get; set; }
    public decimal MaxSellingPrice { get; set; }
    public bool IsActive { get; set; }
}

public class ProductDetailDto
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Guid? SubCategoryId { get; set; }
    public string? SubCategoryName { get; set; }
    public Guid? BrandId { get; set; }
    public string? BrandName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; }
    public List<VariantDetailDto> Variants { get; set; } = new();
}

public class VariantDetailDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? PrimaryBarcode { get; set; }
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string UnitSymbol { get; set; } = string.Empty;
    public bool AllowDecimals { get; set; }
    public Guid? TaxRateId { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public string? Size { get; set; }
    public string? Colour { get; set; }
    public string? Model { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal MRP { get; set; }
    public decimal WholesalePrice { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; }
    public List<string> Barcodes { get; set; } = new();
}

public class CreateProductRequest
{
    public Guid CategoryId { get; set; }
    public Guid? SubCategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? HsnCode { get; set; }
    public List<CreateVariantRequest> Variants { get; set; } = new();
}

public class UpdateProductRequest
{
    public Guid CategoryId { get; set; }
    public Guid? SubCategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;
    public List<UpdateVariantRequest> Variants { get; set; } = new();
}

public class UpdateVariantRequest
{
    public Guid? Id { get; set; } // Null for a newly added variant
    public string VariantName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string? PrimaryBarcode { get; set; }
    public Guid UnitId { get; set; }
    public Guid? TaxRateId { get; set; }
    public string? Size { get; set; }
    public string? Colour { get; set; }
    public string? Model { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal MRP { get; set; }
    public decimal WholesalePrice { get; set; }
    public decimal ReorderLevel { get; set; } = 5.0m;
    public bool IsActive { get; set; } = true;
}

public class CreateVariantRequest
{
    public string VariantName { get; set; } = string.Empty;
    public string? SKU { get; set; }
    public string? PrimaryBarcode { get; set; }
    public Guid UnitId { get; set; }
    public Guid? TaxRateId { get; set; }
    public string? Size { get; set; }
    public string? Colour { get; set; }
    public string? Model { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal MRP { get; set; }
    public decimal WholesalePrice { get; set; }
    public decimal ReorderLevel { get; set; } = 5.0m;
    public List<string> AdditionalBarcodes { get; set; } = new();
}

public class ProductLookupDto
{
    public Guid ProductId { get; set; }
    public Guid VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? AliasName { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string FullDisplayName => string.IsNullOrWhiteSpace(VariantName) ? ProductName : $"{ProductName} - {VariantName}";
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? BrandName { get; set; }
    public string UnitSymbol { get; set; } = string.Empty;
    public bool AllowDecimals { get; set; }
    public int DecimalPlaces { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal MRP { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public string? HsnCode { get; set; }
    public decimal CurrentStock { get; set; }
}
