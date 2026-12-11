using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Identity;

public class Role : BaseEntity
{
    public Guid? TenantId { get; set; } // Null for system global roles
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; } = false;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class Permission : BaseEntity
{
    public string Code { get; set; } = string.Empty; // e.g., "sales.create", "inventory.view"
    public string Category { get; set; } = string.Empty; // "Sales", "Inventory", "Users", "Tenants"
    public string Description { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class UserRole
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
}

public class RolePermission
{
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }

    public Guid PermissionId { get; set; }
    public Permission? Permission { get; set; }
}

public class UserBranchAccess : BaseEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid BranchId { get; set; }
    public bool IsDefault { get; set; } = false;
}
