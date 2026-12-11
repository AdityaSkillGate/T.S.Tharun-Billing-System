using System.Security.Claims;
using AdityaPos.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AdityaPos.Infrastructure.Services;

public class CurrentTenantService : ICurrentTenantService
{
    private Guid? _tenantId;

    public Guid? TenantId => _tenantId;

    public void SetTenantId(Guid tenantId)
    {
        _tenantId = tenantId;
    }
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var idClaim = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(idClaim, out var id) ? id : null;
        }
    }

    public string? Username => User?.FindFirst(ClaimTypes.Name)?.Value;

    public Guid? TenantId
    {
        get
        {
            var tenantClaim = User?.FindFirst("tenant_id")?.Value;
            return Guid.TryParse(tenantClaim, out var id) ? id : null;
        }
    }

    public Guid? BranchId
    {
        get
        {
            var branchClaim = User?.FindFirst("branch_id")?.Value;
            return Guid.TryParse(branchClaim, out var id) ? id : null;
        }
    }

    public bool IsSuperAdmin
    {
        get
        {
            var claim = User?.FindFirst("is_super_admin")?.Value;
            return bool.TryParse(claim, out var isSuper) && isSuper;
        }
    }

    public IReadOnlyList<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();

    public IReadOnlyList<string> Permissions =>
        User?.FindAll("permission").Select(c => c.Value).ToList() ?? new List<string>();
}
