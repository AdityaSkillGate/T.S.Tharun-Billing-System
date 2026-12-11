using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Organization;

public class Branch : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string BranchCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsMainBranch { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; }
    public string? Pincode { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? InvoicePrefix { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public ICollection<Counter> Counters { get; set; } = new List<Counter>();
}
