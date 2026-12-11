using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Audit;

public class AuditLog : BaseEntity
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty; // Create, Update, Delete, Login, Logout
    public string EntityName { get; set; } = string.Empty; // Tenant, Company, Branch, User, etc.
    public string? EntityId { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
