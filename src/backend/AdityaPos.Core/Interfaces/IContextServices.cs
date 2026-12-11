namespace AdityaPos.Core.Interfaces;

public interface ICurrentTenantService
{
    Guid? TenantId { get; }
    void SetTenantId(Guid tenantId);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Username { get; }
    Guid? TenantId { get; }
    Guid? BranchId { get; }
    bool IsSuperAdmin { get; }
    IReadOnlyList<string> Roles { get; }
    IReadOnlyList<string> Permissions { get; }
}
