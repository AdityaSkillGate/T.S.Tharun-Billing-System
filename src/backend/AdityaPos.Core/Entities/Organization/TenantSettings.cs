using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Organization;

public class TenantSetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Group { get; set; } = "General"; // General, Billing, Tax, Inventory, Print
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Tenant? Tenant { get; set; }
}

public class TenantModule : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string ModuleCode { get; set; } = string.Empty; // GST_BILLING, BARCODE, BATCH_MGMT, CUSTOMER_CREDIT, etc.
    public string ModuleName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public string? ConfigurationJson { get; set; }

    public Tenant? Tenant { get; set; }
}
