using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Organization;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public BusinessProfileType ProfileType { get; set; } = BusinessProfileType.GeneralRetail;
    public bool IsActive { get; set; } = true;
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? DatabaseConnectionString { get; set; }

    public ICollection<Company> Companies { get; set; } = new List<Company>();
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<TenantSetting> Settings { get; set; } = new List<TenantSetting>();
    public ICollection<TenantModule> Modules { get; set; } = new List<TenantModule>();
}
