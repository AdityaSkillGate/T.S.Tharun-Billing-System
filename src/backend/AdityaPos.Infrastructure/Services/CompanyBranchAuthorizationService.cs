using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class CompanyBranchAuthorizationService : ICompanyBranchAuthorizationService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    public CompanyBranchAuthorizationService(
        AppDbContext context,
        ICurrentTenantService currentTenantService)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentTenantService = currentTenantService ?? throw new ArgumentNullException(nameof(currentTenantService));
    }

    private Guid RequireTenantId() =>
        _currentTenantService.TenantId
        ?? throw new UnauthorizedAccessException("Tenant context is required.");

    public async Task<bool> IsAdminAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.IsActive, cancellationToken);

        if (user == null) return false;
        if (!user.IsSuperAdmin && user.TenantId != tenantId) return false;
        if (user.IsSuperAdmin) return true;

        return user.UserRoles.Any(ur => ur.Role != null &&
            (ur.Role.Name.Contains("Owner", StringComparison.OrdinalIgnoreCase) ||
             ur.Role.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
             ur.Role.Name.Contains("Manager", StringComparison.OrdinalIgnoreCase)));
    }

    public async Task EnsureAdminAccessAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await IsAdminAsync(userId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Administrator or Manager authorization is required for this action.");
        }
    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default)
    {
        if (await IsAdminAsync(userId, cancellationToken)) return true;

        var tenantId = RequireTenantId();
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role!)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.IsActive && u.TenantId == tenantId, cancellationToken);

        if (user == null) return false;

        return user.UserRoles.Any(ur => ur.Role != null &&
            ur.Role.RolePermissions.Any(rp => rp.Permission != null &&
                rp.Permission.Code.Equals(permissionCode, StringComparison.OrdinalIgnoreCase)));
    }

    public async Task EnsurePermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default)
    {
        if (!await HasPermissionAsync(userId, permissionCode, cancellationToken))
        {
            throw new UnauthorizedAccessException($"Permission '{permissionCode}' or Manager authorization is required for this action.");
        }
    }

    public async Task<IReadOnlyList<Guid>> GetAuthorizedBranchIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.BranchAccesses)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.IsActive, cancellationToken);

        if (user == null) return Array.Empty<Guid>();
        if (!user.IsSuperAdmin && user.TenantId != tenantId) return Array.Empty<Guid>();

        bool isTenantWideRole = user.IsSuperAdmin || user.UserRoles.Any(ur => ur.Role != null &&
            (ur.Role.Name.Equals("Tenant Owner", StringComparison.OrdinalIgnoreCase) ||
             ur.Role.Name.Equals("Platform Super Admin", StringComparison.OrdinalIgnoreCase)));

        if (isTenantWideRole)
        {
            return await _context.Branches
                .AsNoTracking()
                .Where(b => b.TenantId == tenantId && b.IsActive)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
        }

        var assignedBranchIds = user.BranchAccesses
            .Select(ba => ba.BranchId)
            .Distinct()
            .ToList();

        if (assignedBranchIds.Count == 0)
            return Array.Empty<Guid>();

        return await _context.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.IsActive && assignedBranchIds.Contains(b.Id))
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetAuthorizedCompanyIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var branchIds = await GetAuthorizedBranchIdsAsync(userId, cancellationToken);
        if (branchIds.Count == 0)
            return Array.Empty<Guid>();

        return await _context.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && branchIds.Contains(b.Id) && b.CompanyId != Guid.Empty)
            .Select(b => b.CompanyId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task EnsureBranchAccessAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default)
    {
        var branchIds = await GetAuthorizedBranchIdsAsync(userId, cancellationToken);
        if (!branchIds.Contains(branchId))
        {
            throw new UnauthorizedAccessException("Access denied: you are not authorized for this branch.");
        }
    }

    public async Task EnsureCompanyAccessAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default)
    {
        var companyIds = await GetAuthorizedCompanyIdsAsync(userId, cancellationToken);
        if (!companyIds.Contains(companyId))
        {
            throw new UnauthorizedAccessException("Access denied: you are not authorized for this company.");
        }
    }
}
