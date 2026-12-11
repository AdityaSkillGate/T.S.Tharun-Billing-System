using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class TenantConfigurationTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public void BusinessProfileTemplate_ShouldContainAllCoreProfiles()
    {
        var templates = BusinessProfileTemplate.GetStandardTemplates();

        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.PaintRetail);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.ElectricalRetail);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.PlumbingRetail);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.HardwareRetail);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.Supermarket);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.ElectronicsRetail);
        Assert.Contains(templates, t => t.ProfileType == BusinessProfileType.GeneralRetail);

        var paintTemplate = templates.First(t => t.ProfileType == BusinessProfileType.PaintRetail);
        Assert.False(paintTemplate.BarcodeMandatory);
        Assert.Contains("Litre (L)", paintTemplate.DefaultUnits);

        var supermarketTemplate = templates.First(t => t.ProfileType == BusinessProfileType.Supermarket);
        Assert.True(supermarketTemplate.BarcodeMandatory);
        Assert.Contains("BATCH_EXPIRY", supermarketTemplate.DefaultModuleCodes);
    }

    [Fact]
    public async Task SeedTenantProfileDefaults_ShouldSeedCustomProfileForTenant()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();

        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Vasanth Supermarket",
            Code = "VSM",
            ProfileType = BusinessProfileType.Supermarket,
            IsActive = true
        };

        using (var context = CreateDbContext(tenantService, dbName))
        {
            context.Tenants.Add(tenant);
            await context.SaveChangesAsync();

            var seeder = new DatabaseSeeder(context, passwordHasher, NullLogger<DatabaseSeeder>.Instance);
            await seeder.SeedTenantProfileDefaultsAsync(tenant, "33ABCDE1234F1Z5");
        }

        // Verify with tenant context
        tenantService.TenantId = tenantId;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var tax = await context.TenantTaxSettings.FirstOrDefaultAsync(t => t.TenantId == tenantId);
            Assert.NotNull(tax);
            Assert.True(tax.IsGstRegistered);
            Assert.Equal("33ABCDE1234F1Z5", tax.GSTIN);

            var inv = await context.TenantInventorySettings.FirstOrDefaultAsync(i => i.TenantId == tenantId);
            Assert.NotNull(inv);
            Assert.True(inv.BarcodeMandatory); // Supermarket default

            var modules = await context.TenantModules.Where(m => m.TenantId == tenantId).ToListAsync();
            Assert.NotEmpty(modules);
            var batchExpiry = modules.FirstOrDefault(m => m.ModuleCode == "BATCH_EXPIRY");
            Assert.NotNull(batchExpiry);
            Assert.True(batchExpiry.IsEnabled);
        }
    }

    [Fact]
    public async Task TaxSettings_ShouldBeIsolatedBetweenTenants()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();

        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        using (var context = CreateDbContext(tenantService, dbName))
        {
            // Tenant A: Regular GST Tax Invoice
            context.TenantTaxSettings.Add(new TenantTaxSetting
            {
                TenantId = tenantAId,
                IsGstRegistered = true,
                GSTIN = "33AAAAA0000A1Z5",
                DefaultDocumentMode = "GST_INVOICE"
            });

            // Tenant B: Non-GST Cash Memo
            context.TenantTaxSettings.Add(new TenantTaxSetting
            {
                TenantId = tenantBId,
                IsGstRegistered = false,
                GSTIN = null,
                DefaultDocumentMode = "NON_GST_BILL"
            });

            await context.SaveChangesAsync();
        }

        // Tenant A checks
        tenantService.TenantId = tenantAId;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var taxA = await context.TenantTaxSettings.FirstOrDefaultAsync();
            Assert.NotNull(taxA);
            Assert.True(taxA.IsGstRegistered);
            Assert.Equal("GST_INVOICE", taxA.DefaultDocumentMode);
        }

        // Tenant B checks
        tenantService.TenantId = tenantBId;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var taxB = await context.TenantTaxSettings.FirstOrDefaultAsync();
            Assert.NotNull(taxB);
            Assert.False(taxB.IsGstRegistered);
            Assert.Equal("NON_GST_BILL", taxB.DefaultDocumentMode);
        }
    }

    [Fact]
    public async Task DatabaseSeeder_ShouldSeedMultiCompanyAndFiveBranches_WithCounters_And_InitialStock()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService(); // null tenant = platform superadmin scope
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        using (var verifyContext = CreateDbContext(tenantService, dbName))
        {
            // Verify Tenant
            var tenant = await verifyContext.Tenants.FirstOrDefaultAsync(t => t.Code == "TSTP");
            Assert.NotNull(tenant);
            Assert.Equal("TS Tharun Paints", tenant.Name);

            // Verify Two Distinct Companies with Confirmed GSTINs
            var companies = await verifyContext.Companies.Where(c => c.TenantId == tenant.Id).ToListAsync();
            Assert.Equal(2, companies.Count);
            Assert.Contains(companies, c => c.GSTIN == "33EXLPS0720R2ZV" && c.TradeName == "T.S. Tharun Paints");
            Assert.Contains(companies, c => c.GSTIN == "33EXLPS0720R1ZW" && c.TradeName == "UniTech Construction Chemicals");

            // Verify Five Active Branches across the Two Companies
            var branches = await verifyContext.Branches.Where(b => b.TenantId == tenant.Id && b.IsActive).ToListAsync();
            Assert.Equal(5, branches.Count);
            Assert.Contains(branches, b => b.BranchCode == "TSTP-SKL" && b.IsMainBranch);
            Assert.Contains(branches, b => b.BranchCode == "TSTP-VLG");
            Assert.Contains(branches, b => b.BranchCode == "UT-MDU" && b.IsMainBranch);
            Assert.Contains(branches, b => b.BranchCode == "UT-TNV");
            Assert.Contains(branches, b => b.BranchCode == "UT-SKL");

            // Verify Counters across branches
            var counters = await verifyContext.Counters.Where(c => c.TenantId == tenant.Id && c.IsActive).ToListAsync();
            Assert.True(counters.Count >= 5);

            // Verify Users (Owner + Dedicated Cashiers for both businesses)
            var users = await verifyContext.Users.Where(u => u.TenantId == tenant.Id).ToListAsync();
            Assert.True(users.Count >= 3);
            Assert.Contains(users, u => u.Username == "tharunadmin");
            Assert.Contains(users, u => u.Username == "tharuncashier");
            Assert.Contains(users, u => u.Username == "unitechcashier");

            // Verify Initial Catalogue & Company-Isolated Bill Stock across the 5 branches
            var variants = await verifyContext.ProductVariants.Where(v => v.TenantId == tenant.Id && v.IsActive).ToListAsync();
            Assert.NotEmpty(variants);

            var branchStocks = await verifyContext.BranchStocks.Where(s => s.TenantId == tenant.Id && !s.IsDeleted).ToListAsync();
            Assert.True(branchStocks.Count >= 5 * 18); // Base multi-branch variants plus company-specific sample bill stock

            var stockTransactions = await verifyContext.StockTransactions
                .Where(t => t.TenantId == tenant.Id && (t.TransactionType == StockTransactionType.OpeningStock || t.TransactionType == StockTransactionType.PurchaseReceipt))
                .ToListAsync();
            Assert.Equal(branchStocks.Count, stockTransactions.Count);
        }
    }
}
