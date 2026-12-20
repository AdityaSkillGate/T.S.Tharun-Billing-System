namespace AdityaPos.Core.DTOs;

public class TenantConfigurationDto
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string BusinessProfile { get; set; } = string.Empty;

    public TaxSettingsDto TaxSettings { get; set; } = new();
    public BrandingSettingsDto Branding { get; set; } = new();
    public InventorySettingsDto InventorySettings { get; set; } = new();
    public List<ModuleSettingDto> Modules { get; set; } = new();
}

public class TaxSettingsDto
{
    public bool IsGstRegistered { get; set; }
    public string? GSTIN { get; set; }
    public string? LegalBusinessName { get; set; }
    public string? TradeName { get; set; }
    public string DefaultDocumentMode { get; set; } = "GST_INVOICE"; // "GST_INVOICE" or "NON_GST_BILL"
    public bool IsTaxInclusivePricing { get; set; }
    public bool IsCompositionScheme { get; set; }
    public string? StateCode { get; set; }
    public string? StateName { get; set; }
    public bool RequireHsnSummary { get; set; }
}

public class UpdateTaxSettingsRequest
{
    public bool IsGstRegistered { get; set; }
    public string? GSTIN { get; set; }
    public string? LegalBusinessName { get; set; }
    public string? TradeName { get; set; }
    public string DefaultDocumentMode { get; set; } = "GST_INVOICE";
    public bool IsTaxInclusivePricing { get; set; } = true;
    public bool IsCompositionScheme { get; set; } = false;
    public string? StateCode { get; set; } = "33";
    public string? StateName { get; set; } = "Tamil Nadu";
    public bool RequireHsnSummary { get; set; } = true;
}

public class BrandingSettingsDto
{
    public string? LogoUrl { get; set; }
    public string HeaderTitle { get; set; } = string.Empty;
    public string? SubHeader { get; set; }
    public string? AddressLine { get; set; }
    public string? ContactInfo { get; set; }
    public string? GstinLabel { get; set; }
    public string? FooterNote { get; set; }
    public string? TermsAndConditions { get; set; }
    public string DefaultPrintFormat { get; set; } = "THERMAL_80MM";
    public bool ShowTaxBreakdownOnReceipt { get; set; }
    public bool ShowBarcodeOnInvoice { get; set; }
}

public class UpdateBrandingRequest
{
    public string? LogoUrl { get; set; }
    public string HeaderTitle { get; set; } = string.Empty;
    public string? SubHeader { get; set; }
    public string? AddressLine { get; set; }
    public string? ContactInfo { get; set; }
    public string? GstinLabel { get; set; }
    public string? FooterNote { get; set; }
    public string? TermsAndConditions { get; set; }
    public string DefaultPrintFormat { get; set; } = "THERMAL_80MM";
    public bool ShowTaxBreakdownOnReceipt { get; set; } = true;
    public bool ShowBarcodeOnInvoice { get; set; } = true;
}

public class InventorySettingsDto
{
    public bool AllowNegativeStock { get; set; }
    public decimal DefaultLowStockThreshold { get; set; }
    public bool AutoGenerateSkuIfEmpty { get; set; }
    public string SkuPrefix { get; set; } = "SKU";
    public bool BarcodeMandatory { get; set; }
    public string CostingMethod { get; set; } = "FIFO";
}

public class UpdateInventorySettingsRequest
{
    public bool AllowNegativeStock { get; set; }
    public decimal DefaultLowStockThreshold { get; set; } = 5.0m;
    public bool AutoGenerateSkuIfEmpty { get; set; } = true;
    public string SkuPrefix { get; set; } = "SKU";
    public bool BarcodeMandatory { get; set; }
    public string CostingMethod { get; set; } = "FIFO";
}

public class ModuleSettingDto
{
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public class UpdateModuleToggleRequest
{
    public string ModuleCode { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public class TableStorageMetricDto
{
    public string TableName { get; set; } = string.Empty;
    public long RowCount { get; set; }
    public decimal DataKb { get; set; }
    public decimal IndexKb { get; set; }
    public decimal TotalKb { get; set; }
}

public class DatabaseCoreCountsDto
{
    public long Sales { get; set; }
    public long SaleItems { get; set; }
    public long SalesReturns { get; set; }
    public long Estimates { get; set; }
    public long Products { get; set; }
    public long ProductVariants { get; set; }
    public long Customers { get; set; }
    public long StockTransactions { get; set; }
    public long RefreshTokens { get; set; }
    public long ExpiredRefreshTokens { get; set; }
    public long AuditLogs { get; set; }
}

public class DatabaseStorageStatusDto
{
    public string Provider { get; set; } = "PostgreSQL";
    public bool IsSupabase { get; set; }
    public string Host { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string PostgresVersion { get; set; } = string.Empty;
    public bool SslEnabled { get; set; }

    public long UsedBytes { get; set; }
    public decimal UsedMb { get; set; }
    public decimal LimitMb { get; set; } = 500m;
    public decimal RemainingMb { get; set; }
    public decimal UsagePercentage { get; set; }
    public string StatusLevel { get; set; } = "Healthy"; // Healthy | Warning | Critical
    public long EstimatedRemainingBills { get; set; }

    public DatabaseCoreCountsDto Counts { get; set; } = new();
    public List<TableStorageMetricDto> TopTables { get; set; } = new();
    public DateTime MeasuredAtUtc { get; set; } = DateTime.UtcNow;
}

public class DatabaseCleanupResultDto
{
    public int DeletedExpiredTokens { get; set; }
    public decimal FreedEstimatedKb { get; set; }
    public DatabaseStorageStatusDto Storage { get; set; } = new();
}

public class FeatureDefinitionDto
{
    public string Key { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool DefaultEnabled { get; set; } = true;
    public bool IsSuggested { get; set; } = false;
    public bool GlobalEnabled { get; set; } = true;
    public bool EffectiveEnabled { get; set; } = true;
    public bool HasBranchOverride { get; set; } = false;
}

public class BranchFeatureMatrixDto
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public List<FeatureDefinitionDto> Features { get; set; } = new();
}

public class FeatureToggleItemRequest
{
    public string FeatureKey { get; set; } = string.Empty;
    public bool? IsEnabled { get; set; } // null removes branch override (inherit global default)
}

public class UpdateBranchFeatureSettingsRequest
{
    public Guid? BranchId { get; set; } // null = global default for all branches
    public List<FeatureToggleItemRequest> Features { get; set; } = new();
}

public class EffectiveFeaturesDto
{
    public Guid? BranchId { get; set; }
    public Dictionary<string, bool> Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
