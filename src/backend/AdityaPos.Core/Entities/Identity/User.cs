using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Identity;

public class User : BaseEntity
{
    public Guid? TenantId { get; set; } // Null for Platform Super Admin
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsSuperAdmin { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<UserBranchAccess> BranchAccesses { get; set; } = new List<UserBranchAccess>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
