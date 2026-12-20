using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Catalogue;

public class Product : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid? SubCategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public string Name { get; set; } = string.Empty; // e.g. "Royale Luxury Emulsion"
    public string? AliasName { get; set; } // Optional short/local search alias name
    public string Code { get; set; } = string.Empty; // e.g. "PRD-ROYALE"
    public string? Description { get; set; }
    public string? HsnCode { get; set; } // e.g. "3209"
    public bool IsActive { get; set; } = true;

    public Category? Category { get; set; }
    public SubCategory? SubCategory { get; set; }
    public Brand? Brand { get; set; }

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}

public class ProductVariant : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductId { get; set; }
    public string VariantName { get; set; } = string.Empty; // e.g. "1 Litre - Brilliant White", "4 Litre"
    public string SKU { get; set; } = string.Empty; // Unique per tenant
    public string? PrimaryBarcode { get; set; } // Optional barcode
    public Guid UnitId { get; set; }
    public Guid? TaxRateId { get; set; }

    // Physical Attributes
    public string? Size { get; set; } // "1L", "4L", "10L", "25mm", "1.5m"
    public string? Colour { get; set; } // "Brilliant White", "Golden Brown"
    public string? Model { get; set; } // "ROY-01", "ECO-100"
    public string? AttributesJson { get; set; } // Flexible dynamic attributes

    // Pricing & Stock Thresholds
    public decimal PurchasePrice { get; set; } = 0.00m;
    public decimal SellingPrice { get; set; } = 0.00m;
    public decimal MRP { get; set; } = 0.00m;
    public decimal WholesalePrice { get; set; } = 0.00m;
    public decimal ReorderLevel { get; set; } = 5.0m;
    public bool IsActive { get; set; } = true;

    public Product? Product { get; set; }
    public Unit? Unit { get; set; }
    public TaxRate? TaxRate { get; set; }

    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
    public ICollection<ProductPrice> Prices { get; set; } = new List<ProductPrice>();
    public ICollection<ProductAttributeValue> AttributeValues { get; set; } = new List<ProductAttributeValue>();
}

public class ProductBarcode : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string BarcodeType { get; set; } = "EAN13"; // "EAN13", "CODE128", "INTERNAL", "QR"
    public bool IsPrimary { get; set; } = false;

    public ProductVariant? ProductVariant { get; set; }
}

public class ProductPrice : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string PriceTier { get; set; } = "RETAIL"; // "RETAIL", "WHOLESALE", "CONTRACTOR", "SPECIAL"
    public decimal Price { get; set; }
    public decimal MinQuantity { get; set; } = 1.0m;

    public ProductVariant? ProductVariant { get; set; }
}

public class AttributeDefinition : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty; // "Volume", "Finish", "Wattage"
    public string DataType { get; set; } = "TEXT"; // "TEXT", "NUMBER", "SELECT"
    public string? AllowedValuesJson { get; set; } // e.g. ["1L", "4L", "10L", "20L"]
    public bool IsRequired { get; set; } = false;
    public bool IsActive { get; set; } = true;
}

public class ProductAttributeValue : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductVariantId { get; set; }
    public Guid AttributeDefinitionId { get; set; }
    public string Value { get; set; } = string.Empty;

    public ProductVariant? ProductVariant { get; set; }
    public AttributeDefinition? AttributeDefinition { get; set; }
}
