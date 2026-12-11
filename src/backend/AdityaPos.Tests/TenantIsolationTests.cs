using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdityaPos.Tests;

public class MockTenantService : ICurrentTenantService
{
    public Guid? TenantId { get; set; }

    public void SetTenantId(Guid tenantId)
    {
        TenantId = tenantId;
    }
}

public class TenantIsolationTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public async Task TenantIsolation_ShouldFilterOutOtherTenantBranches()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();

        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        // Seed data without tenant filter
        tenantService.TenantId = null;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var branchA = new Branch
            {
                Id = Guid.NewGuid(),
                TenantId = tenantAId,
                CompanyId = Guid.NewGuid(),
                BranchCode = "BR-A-01",
                Name = "Tenant A Branch",
                IsActive = true
            };

            var branchB = new Branch
            {
                Id = Guid.NewGuid(),
                TenantId = tenantBId,
                CompanyId = Guid.NewGuid(),
                BranchCode = "BR-B-01",
                Name = "Tenant B Branch",
                IsActive = true
            };

            context.Branches.AddRange(branchA, branchB);
            await context.SaveChangesAsync();
        }

        // Test Tenant A Context
        tenantService.TenantId = tenantAId;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var branches = await context.Branches.ToListAsync();
            Assert.Single(branches);
            Assert.Equal("Tenant A Branch", branches[0].Name);
            Assert.Equal(tenantAId, branches[0].TenantId);
        }

        // Test Tenant B Context
        tenantService.TenantId = tenantBId;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var branches = await context.Branches.ToListAsync();
            Assert.Single(branches);
            Assert.Equal("Tenant B Branch", branches[0].Name);
            Assert.Equal(tenantBId, branches[0].TenantId);
        }
    }

    [Fact]
    public async Task TenantIsolation_SuperAdminWithNoTenant_ShouldAccessAllBranches()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();

        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        using (var context = CreateDbContext(tenantService, dbName))
        {
            context.Branches.AddRange(
                new Branch { TenantId = tenantAId, CompanyId = Guid.NewGuid(), BranchCode = "A1", Name = "Branch A1" },
                new Branch { TenantId = tenantBId, CompanyId = Guid.NewGuid(), BranchCode = "B1", Name = "Branch B1" }
            );
            await context.SaveChangesAsync();
        }

        // Super Admin context (TenantId = null)
        tenantService.TenantId = null;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var allBranches = await context.Branches.ToListAsync();
            Assert.Equal(2, allBranches.Count);
        }
    }
}
