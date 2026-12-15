using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;

    public AuthController(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthLimiter")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _context.Users
            .IgnoreQueryFilters()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r!.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.BranchAccesses)
            .FirstOrDefaultAsync(u =>
                (u.Username.ToLower() == request.UsernameOrEmail.ToLower() ||
                 u.Email.ToLower() == request.UsernameOrEmail.ToLower()) &&
                !u.IsDeleted);

        if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid username or password" });
        }

        if (!user.IsActive)
        {
            return Unauthorized(new { message = "User account is deactivated" });
        }

        if (user.TenantId.HasValue)
        {
            var tenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == user.TenantId.Value);
            if (tenant == null || !tenant.IsActive)
            {
                return Unauthorized(new { message = "Tenant account is inactive or suspended" });
            }
        }

        var roles = user.UserRoles
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role!.Name)
            .ToList();

        var permissions = user.UserRoles
            .Where(ur => ur.Role != null)
            .SelectMany(ur => ur.Role!.RolePermissions)
            .Where(rp => rp.Permission != null)
            .Select(rp => rp.Permission!.Code)
            .Distinct()
            .ToList();

        var defaultBranch = user.BranchAccesses.FirstOrDefault(b => b.IsDefault)?.BranchId
            ?? user.BranchAccesses.FirstOrDefault()?.BranchId;

        var (accessToken, expiresAt) = _jwtTokenService.GenerateAccessToken(user, roles, permissions, defaultBranch);
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var refreshToken = _jwtTokenService.GenerateRefreshToken(user.Id, ipAddress);

        _context.RefreshTokens.Add(refreshToken);
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        Guid? effectiveTenantId = user.TenantId;
        string? tenantName = null;
        if (!effectiveTenantId.HasValue && user.IsSuperAdmin)
        {
            var defaultTenant = await _context.Tenants.IgnoreQueryFilters()
                .Where(t => t.IsActive && !t.IsDeleted)
                .OrderByDescending(t => t.Code == "TSTP")
                .FirstOrDefaultAsync();
            effectiveTenantId = defaultTenant?.Id;
            tenantName = defaultTenant?.Name;
        }
        else if (effectiveTenantId.HasValue)
        {
            var tenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == effectiveTenantId.Value);
            tenantName = tenant?.Name;
        }

        var branchAccessDtos = new List<BranchAccessDto>();
        if (user.BranchAccesses.Any())
        {
            var branchIds = user.BranchAccesses.Select(ba => ba.BranchId).ToList();
            var branches = await _context.Branches.IgnoreQueryFilters()
                .Include(b => b.Company)
                .Where(b => branchIds.Contains(b.Id) && b.IsActive && !b.IsDeleted)
                .OrderBy(b => b.BranchCode)
                .ToListAsync();

            branchAccessDtos = branches.Select(br =>
            {
                var ba = user.BranchAccesses.FirstOrDefault(x => x.BranchId == br.Id);
                return new BranchAccessDto
                {
                    BranchId = br.Id,
                    BranchName = br.Name,
                    BranchCode = br.BranchCode,
                    CompanyId = br.CompanyId,
                    CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? "",
                    CompanyGstin = br.Company?.GSTIN ?? "",
                    IsDefault = ba?.IsDefault ?? false
                };
            }).ToList();
        }
        else if (user.IsSuperAdmin && effectiveTenantId.HasValue)
        {
            var branches = await _context.Branches.IgnoreQueryFilters()
                .Include(b => b.Company)
                .Where(b => b.TenantId == effectiveTenantId.Value && b.IsActive && !b.IsDeleted)
                .OrderBy(b => b.BranchCode)
                .ToListAsync();

            branchAccessDtos = branches.Select((br, idx) => new BranchAccessDto
            {
                BranchId = br.Id,
                BranchName = br.Name,
                BranchCode = br.BranchCode,
                CompanyId = br.CompanyId,
                CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? "",
                CompanyGstin = br.Company?.GSTIN ?? "",
                IsDefault = br.BranchCode == "TSTP-SKL" || idx == 0
            }).ToList();
        }

        return Ok(new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresAt = expiresAt,
            User = new UserDto
            {
                Id = user.Id,
                TenantId = effectiveTenantId,
                TenantName = tenantName,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                IsSuperAdmin = user.IsSuperAdmin,
                Roles = roles,
                Permissions = permissions,
                Branches = branchAccessDtos
            }
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var user = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.BranchAccesses)
            .FirstOrDefaultAsync(u => u.Id == userId.Value);

        if (user == null)
        {
            return NotFound();
        }

        Guid? effectiveTenantId = user.TenantId;
        string? tenantName = null;
        if (!effectiveTenantId.HasValue && user.IsSuperAdmin)
        {
            var defaultTenant = await _context.Tenants.IgnoreQueryFilters()
                .Where(t => t.IsActive && !t.IsDeleted)
                .OrderByDescending(t => t.Code == "TSTP")
                .FirstOrDefaultAsync();
            effectiveTenantId = defaultTenant?.Id;
            tenantName = defaultTenant?.Name;
        }
        else if (effectiveTenantId.HasValue)
        {
            var tenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == effectiveTenantId.Value);
            tenantName = tenant?.Name;
        }

        var branchAccessDtos = new List<BranchAccessDto>();
        if (user.BranchAccesses.Any())
        {
            var branchIds = user.BranchAccesses.Select(ba => ba.BranchId).ToList();
            var branches = await _context.Branches.IgnoreQueryFilters()
                .Include(b => b.Company)
                .Where(b => branchIds.Contains(b.Id) && b.IsActive && !b.IsDeleted)
                .OrderBy(b => b.BranchCode)
                .ToListAsync();

            branchAccessDtos = branches.Select(br =>
            {
                var ba = user.BranchAccesses.FirstOrDefault(x => x.BranchId == br.Id);
                return new BranchAccessDto
                {
                    BranchId = br.Id,
                    BranchName = br.Name,
                    BranchCode = br.BranchCode,
                    CompanyId = br.CompanyId,
                    CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? "",
                    CompanyGstin = br.Company?.GSTIN ?? "",
                    IsDefault = ba?.IsDefault ?? false
                };
            }).ToList();
        }
        else if (user.IsSuperAdmin && effectiveTenantId.HasValue)
        {
            var branches = await _context.Branches.IgnoreQueryFilters()
                .Include(b => b.Company)
                .Where(b => b.TenantId == effectiveTenantId.Value && b.IsActive && !b.IsDeleted)
                .OrderBy(b => b.BranchCode)
                .ToListAsync();

            branchAccessDtos = branches.Select((br, idx) => new BranchAccessDto
            {
                BranchId = br.Id,
                BranchName = br.Name,
                BranchCode = br.BranchCode,
                CompanyId = br.CompanyId,
                CompanyName = br.Company?.TradeName ?? br.Company?.LegalName ?? "",
                CompanyGstin = br.Company?.GSTIN ?? "",
                IsDefault = br.BranchCode == "TSTP-SKL" || idx == 0
            }).ToList();
        }

        return Ok(new UserDto
        {
            Id = user.Id,
            TenantId = effectiveTenantId,
            TenantName = tenantName,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            IsSuperAdmin = user.IsSuperAdmin,
            Roles = _currentUserService.Roles.ToList(),
            Permissions = _currentUserService.Permissions.ToList(),
            Branches = branchAccessDtos
        });
    }
}
