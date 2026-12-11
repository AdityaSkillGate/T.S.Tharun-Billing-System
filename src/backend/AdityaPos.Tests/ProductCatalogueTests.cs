using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdityaPos.Tests;

public class ProductCatalogueTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, tenantService);
    }

    [Fact]
    public async Task ProductAndVariant_ShouldCreateWithOptionalBarcode()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var tenantId = Guid.NewGuid();
        tenantService.TenantId = tenantId;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var unitLtr = new Unit { TenantId = tenantId, Name = "Litre", Code = "LTR", Symbol = "L", AllowDecimals = true };
            var cat = new Category { TenantId = tenantId, Name = "Paints", Code = "PNT" };
            var brand = new Brand { TenantId = tenantId, Name = "Asian Paints", Code = "ASIAN" };
            context.Units.Add(unitLtr);
            context.Categories.Add(cat);
            context.Brands.Add(brand);
            await context.SaveChangesAsync();

            var product = new Product
            {
                TenantId = tenantId,
                CategoryId = cat.Id,
                BrandId = brand.Id,
                Name = "Royale Luxury Emulsion",
                Code = "ROY-01",
                HsnCode = "3209"
            };
            context.Products.Add(product);
            await context.SaveChangesAsync();

            // Variant with barcode
            var variant1L = new ProductVariant
            {
                TenantId = tenantId,
                ProductId = product.Id,
                VariantName = "1 Litre",
                SKU = "ROY-01-1L",
                PrimaryBarcode = "8901234001015",
                UnitId = unitLtr.Id,
                PurchasePrice = 500,
                SellingPrice = 650,
                MRP = 700
            };

            // Variant WITHOUT barcode (demonstrating barcode is strictly optional!)
            var variant10L = new ProductVariant
            {
                TenantId = tenantId,
                ProductId = product.Id,
                VariantName = "10 Litre",
                SKU = "ROY-01-10L",
                PrimaryBarcode = null,
                UnitId = unitLtr.Id,
                PurchasePrice = 4500,
                SellingPrice = 5800,
                MRP = 6200
            };

            context.ProductVariants.AddRange(variant1L, variant10L);
            await context.SaveChangesAsync();
        }

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var variants = await context.ProductVariants.Where(v => v.TenantId == tenantId).ToListAsync();
            Assert.Equal(2, variants.Count);
            Assert.NotNull(variants.First(v => v.SKU == "ROY-01-1L").PrimaryBarcode);
            Assert.Null(variants.First(v => v.SKU == "ROY-01-10L").PrimaryBarcode);
        }
    }

    [Fact]
    public async Task ProductCatalogue_ShouldBeStrictlyIsolatedBetweenTenants()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        using (var context = CreateDbContext(tenantService, dbName))
        {
            // Tenant A Product
            context.Products.Add(new Product
            {
                TenantId = tenantA,
                CategoryId = Guid.NewGuid(),
                Name = "Asian Paints Royale",
                Code = "PRD-A-01"
            });

            // Tenant B Product
            context.Products.Add(new Product
            {
                TenantId = tenantB,
                CategoryId = Guid.NewGuid(),
                Name = "Havells 1.5 sqmm Wire",
                Code = "PRD-B-01"
            });

            await context.SaveChangesAsync();
        }

        // Under Tenant A
        tenantService.TenantId = tenantA;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var products = await context.Products.ToListAsync();
            Assert.Single(products);
            Assert.Equal("Asian Paints Royale", products[0].Name);
        }

        // Under Tenant B
        tenantService.TenantId = tenantB;
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var products = await context.Products.ToListAsync();
            Assert.Single(products);
            Assert.Equal("Havells 1.5 sqmm Wire", products[0].Name);
        }
    }

    [Fact]
    public async Task UnitDecimals_ShouldAllowFractionalQuantities()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var tenantId = Guid.NewGuid();
        tenantService.TenantId = tenantId;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var kgUnit = new Unit
            {
                TenantId = tenantId,
                Name = "Kilogram",
                Code = "KGS",
                Symbol = "kg",
                AllowDecimals = true,
                DecimalPlaces = 3
            };

            var pcUnit = new Unit
            {
                TenantId = tenantId,
                Name = "Piece",
                Code = "PCS",
                Symbol = "pc",
                AllowDecimals = false,
                DecimalPlaces = 0
            };

            context.Units.AddRange(kgUnit, pcUnit);
            await context.SaveChangesAsync();
        }

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var kg = await context.Units.FirstAsync(u => u.Code == "KGS");
            var pc = await context.Units.FirstAsync(u => u.Code == "PCS");

            Assert.True(kg.AllowDecimals);
            Assert.Equal(3, kg.DecimalPlaces);

            Assert.False(pc.AllowDecimals);
            Assert.Equal(0, pc.DecimalPlaces);
        }
    }
}
