using AdityaPos.Api.Controllers;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class RoleAccessAndCatalogResetTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public async Task RealProductCatalogSeeder_ShouldPurgeSampleData_AndImport141UniqueProductsWithZeroStockAndNoSuppliers()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, NullLogger<DatabaseSeeder>.Instance);
            await seeder.SeedAsync();

            // Pre-check: old sample data existed before reset
            Assert.True(await context.Suppliers.IgnoreQueryFilters().AnyAsync());
            Assert.True(await context.BranchStocks.IgnoreQueryFilters().AnyAsync(b => b.CurrentStock > 0m));

            var summary = await RealProductCatalogSeeder.PurgeSampleDataAndImportRealProductsAsync(
                context, passwordHasher, NullLogger.Instance);

            Assert.Equal(884, summary.VariantsCreated);
            Assert.Equal(884 * 5, summary.ZeroBranchStocksCreated);
        }

        using (var verifyContext = CreateDbContext(tenantService, dbName))
        {
            Assert.Equal(0, await verifyContext.Suppliers.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verifyContext.Customers.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verifyContext.Sales.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verifyContext.PurchaseOrders.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verifyContext.PurchaseReceipts.IgnoreQueryFilters().CountAsync());
            Assert.Equal(0, await verifyContext.StockTransactions.IgnoreQueryFilters().CountAsync());

            var variants = await verifyContext.ProductVariants.IgnoreQueryFilters()
                .Include(v => v.TaxRate)
                .Include(v => v.Unit)
                .ToListAsync();
            Assert.Equal(884, variants.Count);
            Assert.Equal(884, variants.Select(v => v.SKU).Distinct(StringComparer.OrdinalIgnoreCase).Count());

            var meterBoard = variants.First(v => v.SKU == "SPK-MBOARD-15X12");
            Assert.Equal(5m, meterBoard.TaxRate!.RatePercentage);

            var keiCoil = variants.First(v => v.SKU == "KEI-10-90M-BK");
            Assert.Equal("COL", keiCoil.Unit!.Code);

            var stocks = await verifyContext.BranchStocks.IgnoreQueryFilters().ToListAsync();
            Assert.Equal(884 * 5, stocks.Count);
            Assert.All(stocks, bs => Assert.Equal(0m, bs.CurrentStock));

            // Check 5 single-branch counter users + passwords
            var counterChecks = new (string Username, string BranchCode, string Password)[]
            {
                ("MDU-UNITECH",  "UT-MDU",   "UNITECH@2026"),
                ("TNV-UNITECH",  "UT-TNV",   "UNITECH@2026"),
                ("SNKL-UNITECH", "UT-SKL",   "UNITECH@2026"),
                ("SNKL-THARUN",  "TSTP-SKL", "THARUN@2026"),
                ("VLG-THARUN",   "TSTP-VLG", "THARUN@2026"),
            };

            foreach (var (username, branchCode, password) in counterChecks)
            {
                var user = await verifyContext.Users.IgnoreQueryFilters()
                    .Include(u => u.BranchAccesses)
                    .FirstOrDefaultAsync(u => u.Username == username && !u.IsDeleted);
                Assert.NotNull(user);
                Assert.True(passwordHasher.VerifyPassword(password, user.PasswordHash));
                Assert.Single(user.BranchAccesses);

                var branch = await verifyContext.Branches.IgnoreQueryFilters()
                    .FirstAsync(b => b.Id == user.BranchAccesses.First().BranchId);
                Assert.Equal(branchCode, branch.BranchCode);
            }
        }
    }

    [Fact]
    public async Task UsersController_AllowsSuperAdminCrud_AndBlocksNonSuperAdmin()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();

        using var context = CreateDbContext(tenantService, dbName);
        var seeder = new DatabaseSeeder(context, passwordHasher, NullLogger<DatabaseSeeder>.Instance);
        await seeder.SeedAsync();

        var superAdmin = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Username == "superadmin");
        var owner = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Username == "tharunadmin");
        var cashierRole = await context.Roles.FirstAsync(r => r.Name == "Cashier");
        var branch = await context.Branches.IgnoreQueryFilters().FirstAsync(b => b.BranchCode == "UT-MDU");

        // 1. Owner calling UsersController -> 403 Forbidden
        var ownerController = new UsersController(context, new MockCurrentUserService
        {
            UserId = owner.Id,
            Username = owner.Username,
            TenantId = owner.TenantId,
            IsSuperAdmin = false,
            Roles = new List<string> { "Tenant Owner" }
        }, passwordHasher);

        var forbiddenRes = await ownerController.GetUsers(CancellationToken.None);
        var forbiddenObj = Assert.IsType<ObjectResult>(forbiddenRes.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenObj.StatusCode);

        // 2. SuperAdmin CRUD lifecycle
        var superController = new UsersController(context, new MockCurrentUserService
        {
            UserId = superAdmin.Id,
            Username = superAdmin.Username,
            IsSuperAdmin = true,
            Roles = new List<string> { "Platform Super Admin" }
        }, passwordHasher);

        var createdRes = await superController.CreateUser(new CreateUserAccountRequest
        {
            Username = "CUSTOM-STAFF",
            Email = "custom@unitech.com",
            FullName = "Custom Counter User",
            Password = "StaffPass@123",
            RoleId = cashierRole.Id,
            IsActive = true,
            BranchIds = new List<Guid> { branch.Id },
            DefaultBranchId = branch.Id
        }, CancellationToken.None);

        var okCreated = Assert.IsType<OkObjectResult>(createdRes.Result);
        var createdDto = Assert.IsType<UserManagementListItemDto>(okCreated.Value);
        Assert.Equal("CUSTOM-STAFF", createdDto.Username);
        Assert.Single(createdDto.Branches);

        // Password Reset
        var pwRes = await superController.ResetPassword(createdDto.Id, new ResetUserPasswordRequest
        {
            NewPassword = "NewPassword@999"
        }, CancellationToken.None);
        Assert.IsType<OkObjectResult>(pwRes);

        var reloaded = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Id == createdDto.Id);
        Assert.True(passwordHasher.VerifyPassword("NewPassword@999", reloaded.PasswordHash));

        // Delete user
        var delRes = await superController.DeleteUser(createdDto.Id, CancellationToken.None);
        Assert.IsType<OkObjectResult>(delRes);

        var deleted = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Id == createdDto.Id);
        Assert.True(deleted.IsDeleted);
        Assert.False(deleted.IsActive);
    }

    [Fact]
    public async Task RestrictedEndpoints_DatabaseStorageAndGstinCredits_RejectOwnerWith403()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();

        using var context = CreateDbContext(tenantService, dbName);
        var seeder = new DatabaseSeeder(context, passwordHasher, NullLogger<DatabaseSeeder>.Instance);
        await seeder.SeedAsync();

        var owner = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Username == "tharunadmin");
        var superAdmin = await context.Users.IgnoreQueryFilters().FirstAsync(u => u.Username == "superadmin");
        tenantService.TenantId = owner.TenantId;

        var ownerUserCtx = new MockCurrentUserService
        {
            UserId = owner.Id,
            Username = owner.Username,
            TenantId = owner.TenantId,
            IsSuperAdmin = false,
            Roles = new List<string> { "Tenant Owner" }
        };

        var superUserCtx = new MockCurrentUserService
        {
            UserId = superAdmin.Id,
            Username = superAdmin.Username,
            TenantId = owner.TenantId,
            IsSuperAdmin = true,
            Roles = new List<string> { "Platform Super Admin" }
        };

        // TenantConfigurationsController database-storage blocked for Owner
        var tenantConfigOwner = new TenantConfigurationsController(context, ownerUserCtx);
        var dbStorageDenied = await tenantConfigOwner.GetDatabaseStorageStatus(CancellationToken.None);
        var dbObj = Assert.IsType<ObjectResult>(dbStorageDenied.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, dbObj.StatusCode);

        // CustomersController gstin/credits blocked for Owner, allowed for SuperAdmin
        var authSvc = new CompanyBranchAuthorizationService(context, tenantService);
        var gstinSvc = new GstinVerificationService(
            context,
            tenantService,
            authSvc,
            new StubNoopGstinClient(),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<GstinVerificationService>.Instance);

        var custSvc = new CustomerService(new CustomerRepository(context), new UnitOfWork(context), tenantService);
        var arSvc = new CustomerReceivableService(context, tenantService);
        var custCtrlOwner = new CustomersController(custSvc, arSvc, ownerUserCtx, gstinSvc);
        var creditsDenied = await custCtrlOwner.GetGstinCreditsDiagnostics(false, CancellationToken.None);
        var creditsDeniedObj = Assert.IsType<ObjectResult>(creditsDenied);
        Assert.Equal(StatusCodes.Status403Forbidden, creditsDeniedObj.StatusCode);

        var custCtrlSuper = new CustomersController(custSvc, arSvc, superUserCtx, gstinSvc);
        var creditsAllowed = await custCtrlSuper.GetGstinCreditsDiagnostics(false, CancellationToken.None);
        Assert.IsType<OkObjectResult>(creditsAllowed);
    }

    [Fact]
    public async Task SyncMissingRealProductsAsync_ShouldAddMissingAsianPaintsWithoutOverwritingExistingStock()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, NullLogger<DatabaseSeeder>.Instance);
            await seeder.SeedAsync();
            await RealProductCatalogSeeder.PurgeSampleDataAndImportRealProductsAsync(
                context, passwordHasher, NullLogger.Instance);

            // Simulate counter staff adding real stock to an existing item, and remove Asian Paints items
            // to mirror an older database before the new supplier bills arrived.
            var existingStock = await context.BranchStocks.IgnoreQueryFilters()
                .FirstAsync(bs => bs.ProductVariant != null && bs.ProductVariant.SKU == "10ADCC315PW-20K");
            existingStock.CurrentStock = 34m;

            var apBrand = await context.Brands.IgnoreQueryFilters().FirstAsync(b => b.Name == "Asian Paints");
            var apVariants = await context.ProductVariants.IgnoreQueryFilters()
                .Where(v => v.Product != null && v.Product.BrandId == apBrand.Id)
                .ToListAsync();
            var apVariantIds = apVariants.Select(v => v.Id).ToHashSet();
            var apStocks = await context.BranchStocks.IgnoreQueryFilters()
                .Where(bs => apVariantIds.Contains(bs.ProductVariantId))
                .ToListAsync();
            var apProducts = await context.Products.IgnoreQueryFilters()
                .Where(p => p.BrandId == apBrand.Id)
                .ToListAsync();

            context.BranchStocks.RemoveRange(apStocks);
            context.ProductVariants.RemoveRange(apVariants);
            context.Products.RemoveRange(apProducts);
            context.Brands.Remove(apBrand);
            await context.SaveChangesAsync();
        }

        using (var syncContext = CreateDbContext(tenantService, dbName))
        {
            var syncResult = await RealProductCatalogSeeder.SyncMissingRealProductsAsync(
                syncContext, NullLogger.Instance);

            Assert.Equal(129, syncResult.VariantsCreated);
            Assert.Equal(129 * 5, syncResult.ZeroStocksCreated);
            Assert.Equal(884, await syncContext.ProductVariants.IgnoreQueryFilters().CountAsync(v => !v.IsDeleted));

            var preservedStock = await syncContext.BranchStocks.IgnoreQueryFilters()
                .FirstAsync(bs => bs.ProductVariant != null && bs.ProductVariant.SKU == "10ADCC315PW-20K");
            Assert.Equal(34m, preservedStock.CurrentStock);

            var secondRun = await RealProductCatalogSeeder.SyncMissingRealProductsAsync(
                syncContext, NullLogger.Instance);
            Assert.Equal(0, secondRun.VariantsCreated);
            Assert.Equal(0, secondRun.ZeroStocksCreated);
        }
    }

    private sealed class StubNoopGstinClient : IGstinApiClient
    {
        public bool IsConfigured => false;

        public Task<GstinProviderLookupResponse> LookupGstinAsync(string gstin, CancellationToken cancellationToken = default)
            => Task.FromResult(new GstinProviderLookupResponse { IsSuccess = false, HttpStatusCode = 503 });

        public Task<GstinApiUsageStatsDto?> GetUsageStatsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<GstinApiUsageStatsDto?>(null);
    }
}
