using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Catalogue;

public class Category : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<SubCategory> SubCategories { get; set; } = new List<SubCategory>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class SubCategory : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Category? Category { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Brand : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Unit : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty; // e.g. "Litre", "Kilogram", "Piece"
    public string Code { get; set; } = string.Empty; // e.g. "LTR", "KGS", "PCS"
    public string Symbol { get; set; } = string.Empty; // "L", "kg", "pc"
    public bool AllowDecimals { get; set; } = false;
    public int DecimalPlaces { get; set; } = 2; // e.g. 2.50 kg
    public bool IsActive { get; set; } = true;

    public ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
}

public class TaxRate : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty; // "GST 18%", "GST 28%", "Exempt"
    public decimal RatePercentage { get; set; } // 18.00
    public decimal CgstRate { get; set; } // 9.00
    public decimal SgstRate { get; set; } // 9.00
    public decimal IgstRate { get; set; } // 18.00
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
}
