namespace AdityaPos.Core.Interfaces;

/// <summary>
/// Enforces tenant, company, branch, and admin-level authorization based on user roles and branch assignments.
/// </summary>
public interface ICompanyBranchAuthorizationService
{
    Task<IReadOnlyList<Guid>> GetAuthorizedCompanyIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetAuthorizedBranchIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task EnsureCompanyAccessAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default);
    Task EnsureBranchAccessAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);
    Task EnsureAdminAccessAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsAdminAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default);
    Task EnsurePermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default);
}
