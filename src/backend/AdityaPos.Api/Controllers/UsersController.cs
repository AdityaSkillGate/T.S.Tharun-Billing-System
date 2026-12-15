using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

public class UserManagementListItemDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsSuperAdmin { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public List<BranchAccessDto> Branches { get; set; } = new();
}

public class UserRoleOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UserManagementMetaDto
{
    public List<UserRoleOptionDto> Roles { get; set; } = new();
    public List<BranchAccessDto> Branches { get; set; } = new();
}

public class CreateUserAccountRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Password { get; set; } = string.Empty;
    public Guid RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Guid> BranchIds { get; set; } = new();
    public Guid? DefaultBranchId { get; set; }
}

public class UpdateUserAccountRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public Guid RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public string? NewPassword { get; set; }
    public List<Guid> BranchIds { get; set; } = new();
    public Guid? DefaultBranchId { get; set; }
}

public class ResetUserPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordHasher _passwordHasher;

    public UsersController(
        AppDbContext context,
        ICurrentUserService currentUserService,
        IPasswordHasher passwordHasher)
    {
        _context = context;
        _currentUserService = currentUserService;
        _passwordHasher = passwordHasher;
    }

    private ActionResult? EnsureSuperAdmin()
    {
        if (!_currentUserService.IsSuperAdmin)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Access denied. Developer Super Admin authorization is required to manage login accounts."
            });
        }
        return null;
    }

    [HttpGet("meta")]
    public async Task<ActionResult<UserManagementMetaDto>> GetMeta(CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        var roles = await _context.Roles
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .OrderBy(r => r.Name)
            .Select(r => new UserRoleOptionDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description
            })
            .ToListAsync(cancellationToken);

        var branches = await _context.Branches
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(b => b.Company)
            .Where(b => b.IsActive && !b.IsDeleted)
            .OrderBy(b => b.BranchCode)
            .Select(b => new BranchAccessDto
            {
                BranchId = b.Id,
                BranchName = b.Name,
                BranchCode = b.BranchCode,
                CompanyId = b.CompanyId,
                CompanyName = b.Company != null ? (b.Company.TradeName ?? b.Company.LegalName) : "",
                CompanyGstin = b.Company != null ? b.Company.GSTIN : "",
                IsDefault = b.IsMainBranch
            })
            .ToListAsync(cancellationToken);

        return Ok(new UserManagementMetaDto
        {
            Roles = roles,
            Branches = branches
        });
    }

    [HttpGet]
    public async Task<ActionResult<List<UserManagementListItemDto>>> GetUsers(CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        var users = await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.BranchAccesses)
            .Where(u => !u.IsDeleted)
            .OrderByDescending(u => u.IsSuperAdmin)
            .ThenBy(u => u.Username)
            .ToListAsync(cancellationToken);

        var allBranches = await _context.Branches
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(b => b.Company)
            .Where(b => !b.IsDeleted)
            .ToDictionaryAsync(b => b.Id, cancellationToken);

        var result = users.Select(u =>
        {
            var primaryRole = u.UserRoles.FirstOrDefault(ur => ur.Role != null)?.Role;
            var branchDtos = u.BranchAccesses
                .Where(ba => allBranches.ContainsKey(ba.BranchId))
                .Select(ba =>
                {
                    var br = allBranches[ba.BranchId];
                    return new BranchAccessDto
                    {
                        BranchId = br.Id,
                        BranchName = br.Name,
                        BranchCode = br.BranchCode,
                        CompanyId = br.CompanyId,
                        CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? "",
                        CompanyGstin = br.Company?.GSTIN ?? "",
                        IsDefault = ba.IsDefault
                    };
                })
                .OrderBy(b => b.BranchCode)
                .ToList();

            return new UserManagementListItemDto
            {
                Id = u.Id,
                TenantId = u.TenantId,
                Username = u.Username,
                Email = u.Email,
                FullName = u.FullName,
                Phone = u.Phone,
                IsSuperAdmin = u.IsSuperAdmin,
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                CreatedAt = u.CreatedAt,
                RoleId = primaryRole?.Id,
                RoleName = primaryRole?.Name ?? (u.IsSuperAdmin ? "Platform Super Admin" : "Staff"),
                Branches = branchDtos
            };
        }).ToList();

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<UserManagementListItemDto>> CreateUser(
        [FromBody] CreateUserAccountRequest request,
        CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        var username = (request.Username ?? "").Trim();
        var email = (request.Email ?? "").Trim();
        var fullName = (request.FullName ?? "").Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(fullName))
            return BadRequest(new { message = "Username, email, and full name are required." });

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            return BadRequest(new { message = "Password must be at least 6 characters." });

        var duplicateUsername = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => !u.IsDeleted && u.Username.ToLower() == username.ToLower(), cancellationToken);
        if (duplicateUsername)
            return Conflict(new { message = $"Username '{username}' is already taken." });

        var duplicateEmail = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => !u.IsDeleted && u.Email.ToLower() == email.ToLower(), cancellationToken);
        if (duplicateEmail)
            return Conflict(new { message = $"Email '{email}' is already registered." });

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId && !r.IsDeleted, cancellationToken);
        if (role == null)
            return BadRequest(new { message = "Selected role does not exist." });

        var isSuperAdminRole = role.Name.Equals("Platform Super Admin", StringComparison.OrdinalIgnoreCase);

        Guid? tenantId = null;
        if (!isSuperAdminRole)
        {
            var defaultTenant = await _context.Tenants.IgnoreQueryFilters()
                .Where(t => t.IsActive && !t.IsDeleted)
                .OrderByDescending(t => t.Code == "TSTP")
                .FirstOrDefaultAsync(cancellationToken);
            if (defaultTenant == null)
                return BadRequest(new { message = "No active store tenant configured." });
            tenantId = defaultTenant.Id;
        }

        var distinctBranchIds = (request.BranchIds ?? new List<Guid>()).Distinct().ToList();
        if (!isSuperAdminRole && !distinctBranchIds.Any() && role.Name.Contains("Owner", StringComparison.OrdinalIgnoreCase) == false)
        {
            return BadRequest(new { message = "Please assign at least one branch for counter/branch staff." });
        }

        if (role.Name.Equals("Tenant Owner", StringComparison.OrdinalIgnoreCase) && !distinctBranchIds.Any() && tenantId.HasValue)
        {
            distinctBranchIds = await _context.Branches.IgnoreQueryFilters()
                .Where(b => b.TenantId == tenantId.Value && b.IsActive && !b.IsDeleted)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
        }

        var user = new User
        {
            TenantId = tenantId,
            Username = username,
            Email = email,
            FullName = fullName,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            IsSuperAdmin = isSuperAdminRole,
            IsActive = request.IsActive
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        _context.UserRoles.Add(new UserRole
        {
            UserId = user.Id,
            RoleId = role.Id
        });

        var defaultBranchId = request.DefaultBranchId.HasValue && distinctBranchIds.Contains(request.DefaultBranchId.Value)
            ? request.DefaultBranchId.Value
            : distinctBranchIds.FirstOrDefault();

        foreach (var bid in distinctBranchIds)
        {
            _context.UserBranchAccesses.Add(new UserBranchAccess
            {
                UserId = user.Id,
                BranchId = bid,
                IsDefault = bid == defaultBranchId
            });
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await GetUserSingleDtoAsync(user.Id, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserManagementListItemDto>> UpdateUser(
        Guid id,
        [FromBody] UpdateUserAccountRequest request,
        CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        var user = await _context.Users
            .IgnoreQueryFilters()
            .Include(u => u.UserRoles)
            .Include(u => u.BranchAccesses)
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);

        if (user == null)
            return NotFound(new { message = "User account not found." });

        var username = (request.Username ?? "").Trim();
        var email = (request.Email ?? "").Trim();
        var fullName = (request.FullName ?? "").Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(fullName))
            return BadRequest(new { message = "Username, email, and full name are required." });

        var duplicateUsername = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.Id != id && !u.IsDeleted && u.Username.ToLower() == username.ToLower(), cancellationToken);
        if (duplicateUsername)
            return Conflict(new { message = $"Username '{username}' is already taken." });

        var duplicateEmail = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.Id != id && !u.IsDeleted && u.Email.ToLower() == email.ToLower(), cancellationToken);
        if (duplicateEmail)
            return Conflict(new { message = $"Email '{email}' is already registered." });

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId && !r.IsDeleted, cancellationToken);
        if (role == null)
            return BadRequest(new { message = "Selected role does not exist." });

        var isSuperAdminRole = role.Name.Equals("Platform Super Admin", StringComparison.OrdinalIgnoreCase);

        if (_currentUserService.UserId == id && (!request.IsActive || !isSuperAdminRole))
            return BadRequest(new { message = "You cannot deactivate or demote your own active Super Admin account." });

        user.Username = username;
        user.Email = email;
        user.FullName = fullName;
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        user.IsActive = request.IsActive;
        user.IsSuperAdmin = isSuperAdminRole;

        if (!isSuperAdminRole && user.TenantId == null)
        {
            var defaultTenant = await _context.Tenants.IgnoreQueryFilters()
                .Where(t => t.IsActive && !t.IsDeleted)
                .OrderByDescending(t => t.Code == "TSTP")
                .FirstOrDefaultAsync(cancellationToken);
            user.TenantId = defaultTenant?.Id;
        }
        else if (isSuperAdminRole)
        {
            user.TenantId = null;
        }

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Length < 6)
                return BadRequest(new { message = "New password must be at least 6 characters." });
            user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        }

        // Replace role assignment
        _context.UserRoles.RemoveRange(user.UserRoles);
        _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

        // Replace branch access assignments
        var distinctBranchIds = (request.BranchIds ?? new List<Guid>()).Distinct().ToList();
        var defaultBranchId = request.DefaultBranchId.HasValue && distinctBranchIds.Contains(request.DefaultBranchId.Value)
            ? request.DefaultBranchId.Value
            : distinctBranchIds.FirstOrDefault();

        _context.UserBranchAccesses.RemoveRange(user.BranchAccesses);
        foreach (var bid in distinctBranchIds)
        {
            _context.UserBranchAccesses.Add(new UserBranchAccess
            {
                UserId = user.Id,
                BranchId = bid,
                IsDefault = bid == defaultBranchId
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await GetUserSingleDtoAsync(user.Id, cancellationToken);
    }

    [HttpPut("{id:guid}/password")]
    public async Task<IActionResult> ResetPassword(
        Guid id,
        [FromBody] ResetUserPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return BadRequest(new { message = "Password must be at least 6 characters." });

        var user = await _context.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);
        if (user == null)
            return NotFound(new { message = "User account not found." });

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);

        var activeTokens = await _context.RefreshTokens.IgnoreQueryFilters()
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { message = $"Password updated successfully for {user.Username}." });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken cancellationToken)
    {
        var denied = EnsureSuperAdmin();
        if (denied != null) return denied;

        if (_currentUserService.UserId == id)
            return BadRequest(new { message = "You cannot delete your own active Super Admin account." });

        var user = await _context.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);
        if (user == null)
            return NotFound(new { message = "User account not found." });

        user.IsDeleted = true;
        user.IsActive = false;

        var activeTokens = await _context.RefreshTokens.IgnoreQueryFilters()
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { message = $"User '{user.Username}' removed successfully." });
    }

    private async Task<ActionResult<UserManagementListItemDto>> GetUserSingleDtoAsync(Guid userId, CancellationToken cancellationToken)
    {
        var list = (await GetUsers(cancellationToken)).Result as OkObjectResult;
        var items = list?.Value as List<UserManagementListItemDto>;
        var found = items?.FirstOrDefault(x => x.Id == userId);
        return found != null ? Ok(found) : NotFound();
    }
}
