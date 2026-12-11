using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Organization;

public class Counter : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string CounterCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public CounterType CounterType { get; set; } = CounterType.RetailPOS;
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }

    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }
}
