using System.Security.Claims;
using AdityaPos.Api.Middleware;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdityaPos.Tests;

public class TenantResolutionSecurityTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public async Task SuperAdmin_WithActiveTenantHeader_SwitchesTenantSuccessfully()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var targetTenantId = Guid.NewGuid();

        using var dbContext = CreateDbContext(tenantService, dbName);
        dbContext.Tenants.Add(new Tenant
        {
            Id = targetTenantId,
            Name = "UniTech Construction Chemicals",
            Code = "UNITECH",
            IsActive = true
        });
        await dbContext.SaveChangesAsync();

        var middleware = new TenantResolutionMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim("is_super_admin", "true"),
            new Claim(ClaimTypes.Role, "Platform Super Admin")
        };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        context.Request.Headers["X-Tenant-ID"] = targetTenantId.ToString();

        await middleware.InvokeAsync(context, tenantService, dbContext);

        Assert.Equal(targetTenantId, tenantService.TenantId);
        Assert.NotEqual(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task SuperAdmin_WithInactiveOrMissingTenantHeader_Returns403Forbidden()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var inactiveTenantId = Guid.NewGuid();

        using var dbContext = CreateDbContext(tenantService, dbName);
        dbContext.Tenants.Add(new Tenant
        {
            Id = inactiveTenantId,
            Name = "Suspended Tenant",
            Code = "SUSPENDED",
            IsActive = false
        });
        await dbContext.SaveChangesAsync();

        var middleware = new TenantResolutionMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim("is_super_admin", "true")
        };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        context.Request.Headers["X-Tenant-ID"] = inactiveTenantId.ToString();

        await middleware.InvokeAsync(context, tenantService, dbContext);

        Assert.Equal(403, context.Response.StatusCode);
        Assert.Null(tenantService.TenantId);
    }

    [Fact]
    public async Task RegularUser_AttemptingCrossTenantSpoofingViaHeader_Returns403Forbidden()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var assignedTenantId = Guid.NewGuid();
        var spoofedTenantId = Guid.NewGuid();

        using var dbContext = CreateDbContext(tenantService, dbName);
        var middleware = new TenantResolutionMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim("tenant_id", assignedTenantId.ToString()),
            new Claim("is_super_admin", "false"),
            new Claim(ClaimTypes.Role, "Branch Cashier")
        };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        context.Request.Headers["X-Tenant-ID"] = spoofedTenantId.ToString(); // Attempt to access another tenant

        await middleware.InvokeAsync(context, tenantService, dbContext);

        // Security check: Must reject cross-tenant access with 403 Forbidden!
        Assert.Equal(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task RegularUser_WithoutHeader_EnforcesTenantFromJwtClaims()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var assignedTenantId = Guid.NewGuid();

        using var dbContext = CreateDbContext(tenantService, dbName);
        var middleware = new TenantResolutionMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim("tenant_id", assignedTenantId.ToString()),
            new Claim("is_super_admin", "false")
        };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        await middleware.InvokeAsync(context, tenantService, dbContext);

        Assert.Equal(assignedTenantId, tenantService.TenantId);
        Assert.NotEqual(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedCaller_WithTenantHeader_IgnoresHeaderCompletely()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var anyTenantId = Guid.NewGuid();

        using var dbContext = CreateDbContext(tenantService, dbName);
        var middleware = new TenantResolutionMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity()); // Unauthenticated!
        context.Request.Headers["X-Tenant-ID"] = anyTenantId.ToString();

        await middleware.InvokeAsync(context, tenantService, dbContext);

        // Unauthenticated request must not have tenant context set via header
        Assert.Null(tenantService.TenantId);
    }
}
