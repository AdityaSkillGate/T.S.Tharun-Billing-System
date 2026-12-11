using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Import;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class ExcelImportTests
{
    private AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options, tenantService);
    }

    private IFormFile CreateMockCsvFile(string content, string fileName = "test_products.csv")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    [Fact]
    public void GenerateTemplateCsv_ShouldContainRequiredColumns()
    {
        var tenantService = new MockTenantService();
        using var context = CreateDbContext(tenantService, Guid.NewGuid().ToString());
        var service = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);

        var csvBytes = service.GenerateTemplateCsv(ImportType.ProductMaster);
        var csvContent = Encoding.UTF8.GetString(csvBytes);

        Assert.Contains("Product Name", csvContent);
        Assert.Contains("Category", csvContent);
        Assert.Contains("Brand", csvContent);
        Assert.Contains("SKU", csvContent);
        Assert.Contains("Selling Price", csvContent);
        Assert.Contains("Opening Stock", csvContent);
        Assert.Contains("Barcode", csvContent);
    }

    [Fact]
    public async Task UploadAndStage_ShouldDetectDuplicateSkusAndMissingNames()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var tenantId = Guid.NewGuid();
        tenantService.TenantId = tenantId;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            var service = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);

            // CSV containing: Row 1 valid, Row 2 duplicate SKU of row 1, Row 3 missing product name
            var csv = new StringBuilder();
            csv.AppendLine("Product Name,Category,Brand,Variant Name,SKU,Barcode,Unit,Purchase Price,Selling Price,MRP,Opening Stock");
            csv.AppendLine("Berger Silk,Interior,Berger,1 Litre,BRG-SLK-1L,8901234005011,L,450,550,600,10");
            csv.AppendLine("Berger Silk Repeat,Interior,Berger,1 Litre,BRG-SLK-1L,8901234005012,L,450,550,600,10"); // Duplicate SKU
            csv.AppendLine(",Interior,Berger,4 Litre,BRG-SLK-4L,,L,1600,1950,2100,5"); // Missing name

            var formFile = CreateMockCsvFile(csv.ToString());
            var preview = await service.UploadAndStageAsync(tenantId, formFile, ImportType.ProductMaster, null);

            Assert.Equal(3, preview.TotalRows);
            Assert.Equal(1, preview.ValidCount);
            Assert.Equal(2, preview.ErrorCount);

            var duplicateSkuRow = preview.Rows.FirstOrDefault(r => r.RowIndex == 3);
            Assert.NotNull(duplicateSkuRow);
            Assert.Equal("ERROR", duplicateSkuRow.Status);
            Assert.Contains("Duplicate SKU", duplicateSkuRow.ErrorMessage);

            var missingNameRow = preview.Rows.FirstOrDefault(r => r.RowIndex == 4);
            Assert.NotNull(missingNameRow);
            Assert.Equal("ERROR", missingNameRow.Status);
            Assert.Contains("Product Name is required", missingNameRow.ErrorMessage);
        }
    }

    [Fact]
    public async Task ExecuteImport_ShouldCreateProductsAndRecordOpeningStockTransactions()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantService = new MockTenantService();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        tenantService.TenantId = tenantId;

        using (var context = CreateDbContext(tenantService, dbName))
        {
            // Seed a branch
            context.Branches.Add(new Branch
            {
                Id = branchId,
                TenantId = tenantId,
                CompanyId = Guid.NewGuid(),
                BranchCode = "MAIN-01",
                Name = "Main Branch"
            });
            await context.SaveChangesAsync();

            var service = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);

            var csv = new StringBuilder();
            csv.AppendLine("Product Name,Category,Brand,Variant Name,SKU,Barcode,Unit,Purchase Price,Selling Price,MRP,Opening Stock");
            csv.AppendLine("Nerolac Impressions,Interior Emulsion,Kansai Nerolac,1 Litre,NER-IMP-1L,8909876001019,L,480,590,640,15");

            var formFile = CreateMockCsvFile(csv.ToString());
            var preview = await service.UploadAndStageAsync(tenantId, formFile, ImportType.ProductMaster, branchId);

            var result = await service.ExecuteImportAsync(tenantId, new ExecuteImportRequest
            {
                JobId = preview.JobId,
                BranchId = branchId,
                UpdateExistingRecords = false
            }, null);

            Assert.True(result.Success);
            Assert.Equal(1, result.ProductsCreated);
            Assert.Equal(1, result.VariantsCreated);
            Assert.Equal(1, result.OpeningStockLedgerEntriesPosted);
        }

        // Verify in Database: Product, Variant, Barcode, BranchStock, and StockTransaction ledger entry
        using (var context = CreateDbContext(tenantService, dbName))
        {
            var product = await context.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.TenantId == tenantId);
            Assert.NotNull(product);
            Assert.Equal("Nerolac Impressions", product.Name);

            var variant = product.Variants.First();
            Assert.Equal("NER-IMP-1L", variant.SKU);
            Assert.Equal(590m, variant.SellingPrice);

            // Verify Branch Stock
            var stock = await context.BranchStocks.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.ProductVariantId == variant.Id);
            Assert.NotNull(stock);
            Assert.Equal(15m, stock.CurrentStock);

            // Verify Audit Ledger Record (Critical Requirement from Section 9 & 10)
            var ledger = await context.StockTransactions.FirstOrDefaultAsync(t => t.TenantId == tenantId && t.ProductVariantId == variant.Id);
            Assert.NotNull(ledger);
            Assert.Equal(StockTransactionType.OpeningStock, ledger.TransactionType);
            Assert.Equal(15m, ledger.QuantityIn);
            Assert.Equal(15m, ledger.BalanceAfter);
            Assert.Contains("EXCEL-IMPORT", ledger.ReferenceDocument);
        }
    }

    [Fact]
    public async Task GenerateTemplateXlsx_ShouldBeReadableByExcelUploadAndStage()
    {
        var tenantService = new MockTenantService();
        var tenantId = Guid.NewGuid();
        tenantService.TenantId = tenantId;

        using var context = CreateDbContext(tenantService, Guid.NewGuid().ToString());
        var service = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);

        var xlsxBytes = service.GenerateTemplateXlsx(ImportType.ProductMaster);
        Assert.NotNull(xlsxBytes);
        Assert.True(xlsxBytes.Length > 200);
        // ZIP signature PK (0x50 0x4B)
        Assert.Equal((byte)'P', xlsxBytes[0]);
        Assert.Equal((byte)'K', xlsxBytes[1]);

        await using var stream = new MemoryStream(xlsxBytes);
        var formFile = new FormFile(stream, 0, xlsxBytes.Length, "file", "ProductMaster_Template.xlsx");
        var preview = await service.UploadAndStageAsync(tenantId, formFile, ImportType.ProductMaster, null);

        Assert.Equal(5, preview.TotalRows);
        Assert.Equal(5, preview.ValidCount);
        Assert.Equal(0, preview.ErrorCount);
        Assert.Contains(preview.Rows, r => r.Sku == "ROY-WHT-1L");
        Assert.Contains(preview.Rows, r => r.Sku == "MYK-ADH-20KG");
    }
}
