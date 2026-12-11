using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class TenantsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly DatabaseSeeder _databaseSeeder;

    public TenantsController(
        AppDbContext context,
        ICurrentUserService currentUserService,
        IPasswordHasher passwordHasher,
        DatabaseSeeder databaseSeeder)
    {
        _context = context;
        _currentUserService = currentUserService;
        _passwordHasher = passwordHasher;
        _databaseSeeder = databaseSeeder;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TenantDto>>> GetTenants()
    {
        if (!_currentUserService.IsSuperAdmin)
        {
            return Forbid();
        }

        var tenants = await _context.Tenants
            .Include(t => t.Branches)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TenantDto
            {
                Id = t.Id,
                Name = t.Name,
                Code = t.Code,
                Slug = t.Slug,
                ProfileType = t.ProfileType,
                IsActive = t.IsActive,
                ContactEmail = t.ContactEmail,
                ContactPhone = t.ContactPhone,
                CreatedAt = t.CreatedAt,
                BranchesCount = t.Branches.Count
            })
            .ToListAsync();

        return Ok(tenants);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TenantDto>> GetTenant(Guid id)
    {
        if (!_currentUserService.IsSuperAdmin && _currentUserService.TenantId != id)
        {
            return Forbid();
        }

        var tenant = await _context.Tenants
            .Include(t => t.Branches)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tenant == null)
        {
            return NotFound();
        }

        return Ok(new TenantDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Code = tenant.Code,
            Slug = tenant.Slug,
            ProfileType = tenant.ProfileType,
            IsActive = tenant.IsActive,
            ContactEmail = tenant.ContactEmail,
            ContactPhone = tenant.ContactPhone,
            CreatedAt = tenant.CreatedAt,
            BranchesCount = tenant.Branches.Count
        });
    }

    [HttpPost]
    public async Task<ActionResult<TenantDto>> CreateTenant([FromBody] CreateTenantRequest request)
    {
        if (!_currentUserService.IsSuperAdmin)
        {
            return Forbid();
        }

        if (await _context.Tenants.AnyAsync(t => t.Code.ToLower() == request.Code.ToLower()))
        {
            return BadRequest(new { message = $"Tenant code '{request.Code}' already exists." });
        }

        if (await _context.Users.AnyAsync(u => u.Username.ToLower() == request.AdminUsername.ToLower()))
        {
            return BadRequest(new { message = $"Username '{request.AdminUsername}' is already taken." });
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var tenant = new Tenant
            {
                Name = request.Name,
                Code = request.Code.ToUpper(),
                Slug = request.Name.ToLower().Replace(" ", "-"),
                ProfileType = request.ProfileType,
                IsActive = true,
                ContactEmail = request.ContactEmail,
                ContactPhone = request.ContactPhone
            };
            _context.Tenants.Add(tenant);
            await _context.SaveChangesAsync();

            // Seed business profile defaults (modules, tax, branding, inventory rules)
            await _databaseSeeder.SeedTenantProfileDefaultsAsync(tenant);

            // Default company for the tenant
            var company = new Company
            {
                TenantId = tenant.Id,
                LegalName = request.Name,
                TradeName = request.Name,
                Email = request.ContactEmail,
                Phone = request.ContactPhone,
                Currency = "INR",
                CurrencySymbol = "₹"
            };
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();

            // Default Main Branch
            var mainBranch = new Branch
            {
                TenantId = tenant.Id,
                CompanyId = company.Id,
                BranchCode = $"{tenant.Code}-BR-01",
                Name = $"{request.Name} - Main Branch",
                IsMainBranch = true,
                IsActive = true,
                Email = request.ContactEmail,
                Phone = request.ContactPhone,
                InvoicePrefix = $"{tenant.Code}/"
            };
            _context.Branches.Add(mainBranch);
            await _context.SaveChangesAsync();

            // Default Counter
            var counter = new Counter
            {
                TenantId = tenant.Id,
                BranchId = mainBranch.Id,
                CounterCode = "CTR-01",
                Name = "POS Counter 1",
                IsActive = true
            };
            _context.Counters.Add(counter);
            await _context.SaveChangesAsync();

            // Tenant Owner Role
            var ownerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Tenant Owner");

            // Tenant Admin User
            var adminUser = new User
            {
                TenantId = tenant.Id,
                Username = request.AdminUsername,
                Email = request.AdminEmail,
                FullName = request.AdminFullName,
                PasswordHash = _passwordHasher.HashPassword(request.AdminPassword),
                IsActive = true,
                IsSuperAdmin = false
            };
            _context.Users.Add(adminUser);
            await _context.SaveChangesAsync();

            if (ownerRole != null)
            {
                _context.UserRoles.Add(new UserRole
                {
                    UserId = adminUser.Id,
                    RoleId = ownerRole.Id
                });
            }

            _context.UserBranchAccesses.Add(new UserBranchAccess
            {
                UserId = adminUser.Id,
                BranchId = mainBranch.Id,
                IsDefault = true
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetTenant), new { id = tenant.Id }, new TenantDto
            {
                Id = tenant.Id,
                Name = tenant.Name,
                Code = tenant.Code,
                Slug = tenant.Slug,
                ProfileType = tenant.ProfileType,
                IsActive = tenant.IsActive,
                ContactEmail = tenant.ContactEmail,
                ContactPhone = tenant.ContactPhone,
                CreatedAt = tenant.CreatedAt,
                BranchesCount = 1
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Failed to onboard tenant", error = ex.Message });
        }
    }
}
