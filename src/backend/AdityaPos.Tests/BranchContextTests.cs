using AdityaPos.Api.Controllers;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AdityaPos.Tests;

public class MockCurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public bool IsSuperAdmin { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();
    public IReadOnlyList<string> Permissions { get; set; } = new List<string>();
}

public class BranchContextTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsAllAssignedBranches_WithDefaultMarker()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var tenantService = new MockTenantService { TenantId = tenantId };
        var currentUserService = new MockCurrentUserService();

        using var dbContext = CreateDbContext(tenantService, dbName);

        var tenant = new Tenant { Id = tenantId, Name = "T.S. Tharun Paints", Code = "THARUN" };
        var company = new Company
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756"
        };
        var branch1 = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CompanyId = company.Id,
            Company = company,
            Name = "T.S. Tharun Paints – Sankarankovil",
            BranchCode = "TST-SKL-01"
        };
        var branch2 = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CompanyId = company.Id,
            Company = company,
            Name = "T.S. Tharun Paints – Vennilingapuram",
            BranchCode = "TST-VLP-02"
        };
        dbContext.Tenants.Add(tenant);
        dbContext.Companies.Add(company);
        dbContext.Branches.AddRange(branch1, branch2);

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Username = "sermaraj_owner",
            Email = "owner@tharunpaints.com",
            FullName = "T. S. Sermaraj",
            PasswordHash = "hash",
            IsActive = true
        };

        user.BranchAccesses.Add(new UserBranchAccess
        {
            UserId = user.Id,
            BranchId = branch1.Id,
            IsDefault = true
        });

        user.BranchAccesses.Add(new UserBranchAccess
        {
            UserId = user.Id,
            BranchId = branch2.Id,
            IsDefault = false
        });

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        currentUserService.UserId = user.Id;
        currentUserService.TenantId = tenantId;
        currentUserService.Roles = new[] { "Store Owner" };
        currentUserService.Permissions = new[] { "pos.billing", "inventory.view" };

        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var jwtService = new JwtTokenService(config);
        var passwordHasher = new PasswordHasher();

        var controller = new AuthController(dbContext, passwordHasher, jwtService, currentUserService);

        // Act
        var result = await controller.GetCurrentUser();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var userDto = Assert.IsType<UserDto>(okResult.Value);

        Assert.Equal(user.Id, userDto.Id);
        Assert.Equal("T. S. Sermaraj", userDto.FullName);
        Assert.NotNull(userDto.Branches);
        Assert.Equal(2, userDto.Branches.Count);

        var defaultBranch = userDto.Branches.FirstOrDefault(b => b.IsDefault);
        Assert.NotNull(defaultBranch);
        Assert.Equal(branch1.Id, defaultBranch.BranchId);
        Assert.Equal("T.S. Tharun Paints – Sankarankovil", defaultBranch.BranchName);
        Assert.Equal("TST-SKL-01", defaultBranch.BranchCode);
        Assert.Equal("33EXLPS0720R1ZW", defaultBranch.CompanyGstin);
        Assert.Equal("T.S. Tharun Paints", defaultBranch.CompanyName);

        var secondBranch = userDto.Branches.FirstOrDefault(b => !b.IsDefault);
        Assert.NotNull(secondBranch);
        Assert.Equal(branch2.Id, secondBranch.BranchId);
        Assert.Equal("T.S. Tharun Paints – Vennilingapuram", secondBranch.BranchName);
        Assert.Equal("TST-VLP-02", secondBranch.BranchCode);
        Assert.Equal("33EXLPS0720R1ZW", secondBranch.CompanyGstin);
        Assert.Equal("T.S. Tharun Paints", secondBranch.CompanyName);
    }
}
