using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class MultiCompanyArchitectureTests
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
    public async Task DatabaseSeeder_ShouldSeedTwoDistinctCompanies_WithConfirmedGstinsAndAddresses()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        using (var verifyContext = CreateDbContext(tenantService, dbName))
        {
            var tenant = await verifyContext.Tenants.FirstOrDefaultAsync(t => t.Code == "TSTP");
            Assert.NotNull(tenant);

            var companies = await verifyContext.Companies.Where(c => c.TenantId == tenant.Id).ToListAsync();
            Assert.Equal(2, companies.Count);

            // Company 1: T.S. Tharun Paints (33EXLPS0720R2ZV)
            var tharun = companies.FirstOrDefault(c => c.GSTIN == "33EXLPS0720R2ZV");
            Assert.NotNull(tharun);
            Assert.Equal("T.S. Tharun Paints", tharun.TradeName);
            Assert.Equal("T.S. Tharun Paints", tharun.LegalName);
            Assert.Equal("33", tharun.StateCode);
            Assert.Equal("Tamil Nadu", tharun.State);
            Assert.Equal("t.s.tharunpaints@gmail.com", tharun.Email);
            Assert.Equal("97505 07565", tharun.Phone);
            Assert.Contains("Sankarankoil", tharun.City);
            Assert.Contains("THIRUVENKADAM", tharun.AddressLine1, StringComparison.OrdinalIgnoreCase);

            // Company 2: UniTech Construction Chemicals (33EXLPS0720R1ZW)
            var unitech = companies.FirstOrDefault(c => c.GSTIN == "33EXLPS0720R1ZW");
            Assert.NotNull(unitech);
            Assert.Equal("UniTech Construction Chemicals", unitech.TradeName);
            Assert.Equal("UniTech Construction Chemicals", unitech.LegalName);
            Assert.Equal("33", unitech.StateCode);
            Assert.Equal("Tamil Nadu", unitech.State);
            Assert.Equal("unitechmdu2013@gmail.com", unitech.Email);
            Assert.Equal("9487857565", unitech.Phone);
            Assert.Contains("Madurai", unitech.City);
        }
    }

    [Fact]
    public async Task DatabaseSeeder_ShouldSeedFiveBranches_CorrectlyMappedToCompaniesWithInvoicePrefixes()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        using (var verifyContext = CreateDbContext(tenantService, dbName))
        {
            var tenant = await verifyContext.Tenants.FirstOrDefaultAsync(t => t.Code == "TSTP");
            Assert.NotNull(tenant);

            var tharunCompany = await verifyContext.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R2ZV");
            var unitechCompany = await verifyContext.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R1ZW");

            var branches = await verifyContext.Branches.Where(b => b.TenantId == tenant.Id && b.IsActive).ToListAsync();
            Assert.Equal(5, branches.Count);

            // Tharun branches
            var tstpSkl = branches.FirstOrDefault(b => b.BranchCode == "TSTP-SKL");
            Assert.NotNull(tstpSkl);
            Assert.Equal(tharunCompany.Id, tstpSkl.CompanyId);
            Assert.True(tstpSkl.IsMainBranch);
            Assert.Equal("TSTP-SKL", tstpSkl.InvoicePrefix);
            Assert.Contains("Sankarankoil", tstpSkl.City);

            var tstpVlg = branches.FirstOrDefault(b => b.BranchCode == "TSTP-VLG");
            Assert.NotNull(tstpVlg);
            Assert.Equal(tharunCompany.Id, tstpVlg.CompanyId);
            Assert.False(tstpVlg.IsMainBranch);
            Assert.Equal("TSTP-VLG", tstpVlg.InvoicePrefix);
            Assert.Contains("Vennilingapuram", tstpVlg.City);

            // UniTech branches
            var utMdu = branches.FirstOrDefault(b => b.BranchCode == "UT-MDU");
            Assert.NotNull(utMdu);
            Assert.Equal(unitechCompany.Id, utMdu.CompanyId);
            Assert.True(utMdu.IsMainBranch);
            Assert.Equal("UT-MDU", utMdu.InvoicePrefix);
            Assert.Contains("Madurai", utMdu.City);

            var utTnv = branches.FirstOrDefault(b => b.BranchCode == "UT-TNV");
            Assert.NotNull(utTnv);
            Assert.Equal(unitechCompany.Id, utTnv.CompanyId);
            Assert.False(utTnv.IsMainBranch);
            Assert.Equal("UT-TNV", utTnv.InvoicePrefix);
            Assert.Contains("Tirunelveli", utTnv.City, StringComparison.OrdinalIgnoreCase);

            var utSkl = branches.FirstOrDefault(b => b.BranchCode == "UT-SKL");
            Assert.NotNull(utSkl);
            Assert.Equal(unitechCompany.Id, utSkl.CompanyId);
            Assert.False(utSkl.IsMainBranch);
            Assert.Equal("UT-SKL", utSkl.InvoicePrefix);
            Assert.Contains("Sankrankovil", utSkl.City);
        }
    }

    [Fact]
    public async Task DatabaseSeeder_ShouldBeIdempotent_WhenRunMultipleTimes()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        // Run seed 1st time
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        // Run seed 2nd time
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        // Verify no duplicates
        using (var verifyContext = CreateDbContext(tenantService, dbName))
        {
            var tenant = await verifyContext.Tenants.FirstOrDefaultAsync(t => t.Code == "TSTP");
            Assert.NotNull(tenant);

            var companies = await verifyContext.Companies.Where(c => c.TenantId == tenant.Id).ToListAsync();
            Assert.Equal(2, companies.Count);

            var activeBranches = await verifyContext.Branches.Where(b => b.TenantId == tenant.Id && b.IsActive).ToListAsync();
            Assert.Equal(5, activeBranches.Count);

            var counters = await verifyContext.Counters.Where(c => c.TenantId == tenant.Id && c.IsActive).ToListAsync();
            Assert.Equal(5, counters.Count);

            var invoiceSequences = await verifyContext.InvoiceSequences.Where(s => s.TenantId == tenant.Id).ToListAsync();
            // 5 branches * 2 document types = 10 sequences
            Assert.Equal(10, invoiceSequences.Count);
        }
    }

    [Fact]
    public async Task SaleService_CreateSale_ShouldSnapshotSellerTaxDetails_AndAssignBranchCompany()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var tenant = await context.Tenants.FirstAsync(t => t.Code == "TSTP");
            tenantService.TenantId = tenant.Id;

            var tharunCompany = await context.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R2ZV");
            var unitechCompany = await context.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R1ZW");

            var tstpSkl = await context.Branches.FirstAsync(b => b.BranchCode == "TSTP-SKL");
            var utMdu = await context.Branches.FirstAsync(b => b.BranchCode == "UT-MDU");

            var variant = await context.ProductVariants.FirstAsync(v => v.TenantId == tenant.Id && v.IsActive);

            var inventoryService = new InventoryService(context, tenantService);
            var saleService = new SaleService(context, tenantService, inventoryService);

            var ownerUser = await context.Users.FirstAsync(u => u.TenantId == tenant.Id && u.Username == "tharunadmin");

            // 1. Checkout at TSTP-SKL (T.S. Tharun Paints)
            var tharunSaleRequest = new CheckoutSaleRequest
            {
                BranchId = tstpSkl.Id,
                DocumentType = DocumentType.GstTaxInvoice,
                CustomerName = "Murugan Hardware",
                CustomerGstin = "33AAAAA1111A1Z1",
                PrimaryPaymentMethod = PaymentMethodType.UPI,
                PaidAmount = 1000m,
                Items = new List<CheckoutSaleItemRequest>
                {
                    new()
                    {
                        ProductVariantId = variant.Id,
                        Quantity = 1m,
                        UnitPrice = 500m
                    }
                }
            };

            var tharunSaleDto = await saleService.CreateSaleAsync(tharunSaleRequest, ownerUser.Id);

            Assert.NotNull(tharunSaleDto);
            Assert.Equal(tharunCompany.Id, tharunSaleDto.CompanyId);
            Assert.Equal("T.S. Tharun Paints", tharunSaleDto.CompanyLegalName);
            Assert.Equal("33EXLPS0720R2ZV", tharunSaleDto.CompanyGstin);
            Assert.StartsWith("TSTP-SKL/2026-27/", tharunSaleDto.InvoiceNumber);

            // 2. Checkout at UT-MDU (UniTech Construction Chemicals)
            var unitechSaleRequest = new CheckoutSaleRequest
            {
                BranchId = utMdu.Id,
                DocumentType = DocumentType.GstTaxInvoice,
                CustomerName = "Madurai Builders",
                CustomerGstin = "33BBBBB2222B2Z2",
                PrimaryPaymentMethod = PaymentMethodType.Card,
                PaidAmount = 1000m,
                Items = new List<CheckoutSaleItemRequest>
                {
                    new()
                    {
                        ProductVariantId = variant.Id,
                        Quantity = 1m,
                        UnitPrice = 750m
                    }
                }
            };

            var unitechSaleDto = await saleService.CreateSaleAsync(unitechSaleRequest, ownerUser.Id);

            Assert.NotNull(unitechSaleDto);
            Assert.Equal(unitechCompany.Id, unitechSaleDto.CompanyId);
            Assert.Equal("UniTech Construction Chemicals", unitechSaleDto.CompanyLegalName);
            Assert.Equal("33EXLPS0720R1ZW", unitechSaleDto.CompanyGstin);
            Assert.StartsWith("UT-MDU/2026-27/", unitechSaleDto.InvoiceNumber);

            // Verify in database entities directly
            var savedTharunSale = await context.Sales.FindAsync(tharunSaleDto.Id);
            Assert.NotNull(savedTharunSale);
            Assert.Equal(tharunCompany.Id, savedTharunSale.CompanyId);
            Assert.Equal("33EXLPS0720R2ZV", savedTharunSale.SellerGstin);

            var savedUnitechSale = await context.Sales.FindAsync(unitechSaleDto.Id);
            Assert.NotNull(savedUnitechSale);
            Assert.Equal(unitechCompany.Id, savedUnitechSale.CompanyId);
            Assert.Equal("33EXLPS0720R1ZW", savedUnitechSale.SellerGstin);
        }
    }

    [Fact]
    public async Task ReportingService_GetGstSummaryReport_ShouldIsolateDataByCompany()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var passwordHasher = new PasswordHasher();
        var logger = NullLogger<DatabaseSeeder>.Instance;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var seeder = new DatabaseSeeder(context, passwordHasher, logger);
            await seeder.SeedAsync();
        }

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var tenant = await context.Tenants.FirstAsync(t => t.Code == "TSTP");
            tenantService.TenantId = tenant.Id;

            var tharunCompany = await context.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R2ZV");
            var unitechCompany = await context.Companies.FirstAsync(c => c.TenantId == tenant.Id && c.GSTIN == "33EXLPS0720R1ZW");

            var tstpSkl = await context.Branches.FirstAsync(b => b.BranchCode == "TSTP-SKL");
            var utMdu = await context.Branches.FirstAsync(b => b.BranchCode == "UT-MDU");

            var variant = await context.ProductVariants.FirstAsync(v => v.TenantId == tenant.Id && v.IsActive);

            var inventoryService = new InventoryService(context, tenantService);
            var ownerUser = await context.Users.FirstAsync(u => u.TenantId == tenant.Id && u.Username == "tharunadmin");
            var saleService = new SaleService(context, tenantService, inventoryService);
            var reportingService = new ReportingService(context, tenantService);

            // Record sale for Tharun: ₹1,180 (Taxable ₹1,000 + GST 18% ₹180)
            await saleService.CreateSaleAsync(new CheckoutSaleRequest
            {
                BranchId = tstpSkl.Id,
                DocumentType = DocumentType.GstTaxInvoice,
                CustomerName = "Customer A",
                PrimaryPaymentMethod = PaymentMethodType.Cash,
                PaidAmount = 1180m,
                Items = new List<CheckoutSaleItemRequest>
                {
                    new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 590m }
                }
            }, ownerUser.Id);

            // Record sale for UniTech: ₹2,360 (Taxable ₹2,000 + GST 18% ₹360)
            await saleService.CreateSaleAsync(new CheckoutSaleRequest
            {
                BranchId = utMdu.Id,
                DocumentType = DocumentType.GstTaxInvoice,
                CustomerName = "Customer B",
                PrimaryPaymentMethod = PaymentMethodType.UPI,
                PaidAmount = 2360m,
                Items = new List<CheckoutSaleItemRequest>
                {
                    new() { ProductVariantId = variant.Id, Quantity = 4m, UnitPrice = 590m }
                }
            }, ownerUser.Id);

            var startDate = DateTime.UtcNow.AddDays(-1);
            var endDate = DateTime.UtcNow.AddDays(1);

            // Act 1: Query GST Summary for Tharun Company
            var tharunGst = await reportingService.GetGstSummaryReportAsync(null, startDate, endDate, tharunCompany.Id);
            Assert.Equal(tharunCompany.Id, tharunGst.CompanyId);
            Assert.Equal("T.S. Tharun Paints", tharunGst.CompanyName);
            Assert.Equal("33EXLPS0720R2ZV", tharunGst.GSTIN);
            Assert.Equal(1, tharunGst.TotalInvoices);
            Assert.Equal(1180m, tharunGst.TotalInvoiceAmount);
            Assert.Equal(180m, tharunGst.TotalTaxCollected);

            // Act 2: Query GST Summary for UniTech Company
            var unitechGst = await reportingService.GetGstSummaryReportAsync(null, startDate, endDate, unitechCompany.Id);
            Assert.Equal(unitechCompany.Id, unitechGst.CompanyId);
            Assert.Equal("UniTech Construction Chemicals", unitechGst.CompanyName);
            Assert.Equal("33EXLPS0720R1ZW", unitechGst.GSTIN);
            Assert.Equal(1, unitechGst.TotalInvoices);
            Assert.Equal(2360m, unitechGst.TotalInvoiceAmount);
            Assert.Equal(360m, unitechGst.TotalTaxCollected);

            // Act 3: Query Owner Dashboard metrics with company filter
            var tharunDashboard = await reportingService.GetOwnerDashboardMetricsAsync(null, tharunCompany.Id);
            Assert.Equal(1180m, tharunDashboard.TodaySales);

            var unitechDashboard = await reportingService.GetOwnerDashboardMetricsAsync(null, unitechCompany.Id);
            Assert.Equal(2360m, unitechDashboard.TodaySales);

            var consolidatedDashboard = await reportingService.GetOwnerDashboardMetricsAsync(null, null);
            Assert.Equal(3540m, consolidatedDashboard.TodaySales);
        }
    }
}
