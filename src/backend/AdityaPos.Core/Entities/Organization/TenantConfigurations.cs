using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Organization;

public class TenantTaxSetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public bool IsGstRegistered { get; set; } = true;
    public string? GSTIN { get; set; }
    public string? LegalBusinessName { get; set; }
    public string? TradeName { get; set; }
    public string DefaultDocumentMode { get; set; } = "GST_INVOICE"; // "GST_INVOICE" or "NON_GST_BILL"
    public bool IsTaxInclusivePricing { get; set; } = true;
    public bool IsCompositionScheme { get; set; } = false;
    public string? StateCode { get; set; } = "33"; // Default 33 for Tamil Nadu
    public string? StateName { get; set; } = "Tamil Nadu";
    public bool RequireHsnSummary { get; set; } = true;

    public Tenant? Tenant { get; set; }
}

public class TenantBranding : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string? LogoUrl { get; set; }
    public string HeaderTitle { get; set; } = string.Empty;
    public string? SubHeader { get; set; }
    public string? AddressLine { get; set; }
    public string? ContactInfo { get; set; }
    public string? GstinLabel { get; set; }
    public string? FooterNote { get; set; } = "Thank you for your business! Goods once sold will not be taken back.";
    public string? TermsAndConditions { get; set; }
    public string DefaultPrintFormat { get; set; } = "THERMAL_80MM"; // "THERMAL_80MM", "A4_INVOICE", "A5_LANDSCAPE"
    public bool ShowTaxBreakdownOnReceipt { get; set; } = true;
    public bool ShowBarcodeOnInvoice { get; set; } = true;

    public Tenant? Tenant { get; set; }
}

public class TenantInventorySetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public bool AllowNegativeStock { get; set; } = false;
    public decimal DefaultLowStockThreshold { get; set; } = 5.0m;
    public bool AutoGenerateSkuIfEmpty { get; set; } = true;
    public string SkuPrefix { get; set; } = "SKU";
    public bool BarcodeMandatory { get; set; } = false;
    public string CostingMethod { get; set; } = "FIFO"; // "FIFO", "WEIGHTED_AVERAGE"

    public Tenant? Tenant { get; set; }
}
