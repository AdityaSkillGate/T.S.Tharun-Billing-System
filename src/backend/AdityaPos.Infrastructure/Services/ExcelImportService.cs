using System.Data;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Import;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using ExcelDataReader;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Services;

public interface IExcelImportService
{
    Task<ImportPreviewDto> UploadAndStageAsync(Guid tenantId, IFormFile file, ImportType importType, Guid? branchId);
    Task<ImportPreviewDto> GetJobPreviewAsync(Guid tenantId, Guid jobId);
    Task<ImportResultDto> ExecuteImportAsync(Guid tenantId, ExecuteImportRequest request, Guid? userId);
    byte[] GenerateTemplateCsv(ImportType type);
    byte[] GenerateTemplateXlsx(ImportType type);
}

public class ExcelImportService : IExcelImportService
{
    private readonly AppDbContext _context;
    private readonly ILogger<ExcelImportService> _logger;

    public ExcelImportService(AppDbContext context, ILogger<ExcelImportService> logger)
    {
        _context = context;
        _logger = logger;
        // Register encoding provider for ExcelDataReader (.NET Core)
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<ImportPreviewDto> UploadAndStageAsync(Guid tenantId, IFormFile file, ImportType importType, Guid? branchId)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("Please upload a valid Excel or CSV file.");
        }

        var importJob = new ImportJob
        {
            TenantId = tenantId,
            BranchId = branchId,
            Type = importType,
            FileName = file.FileName,
            FileSizeBytes = file.Length,
            Status = ImportStatus.Validating,
            CreatedAt = DateTime.UtcNow
        };
        _context.ImportJobs.Add(importJob);
        await _context.SaveChangesAsync();

        var stagedRows = new List<ImportJobRow>();
        var errors = new List<ImportErrorLog>();

        using (var stream = file.OpenReadStream())
        using (var reader = Path.GetExtension(file.FileName).ToLower() == ".csv"
            ? ExcelReaderFactory.CreateCsvReader(stream)
            : ExcelReaderFactory.CreateReader(stream))
        {
            var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            });

            if (dataSet.Tables.Count == 0)
            {
                throw new InvalidOperationException("The uploaded workbook contains no worksheets.");
            }

            var table = dataSet.Tables[0];
            var seenSkusInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenBarcodesInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Fetch existing SKUs and Barcodes for this tenant to check database duplicates
            var existingSkus = await _context.ProductVariants
                .Where(v => v.TenantId == tenantId)
                .Select(v => v.SKU.ToLower())
                .ToListAsync();

            var existingBarcodes = await _context.ProductBarcodes
                .Where(b => b.TenantId == tenantId)
                .Select(b => b.Barcode.ToLower())
                .ToListAsync();

            int rowIndex = 1; // 1-based (row 1 is header)
            foreach (DataRow row in table.Rows)
            {
                rowIndex++;
                var rowData = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                foreach (DataColumn col in table.Columns)
                {
                    rowData[col.ColumnName.Trim()] = row[col]?.ToString()?.Trim();
                }

                var prodName = GetColumnValue(rowData, "Product Name", "ProductName", "Name", "Item Name");
                var category = GetColumnValue(rowData, "Category", "Category Name", "Department");
                var brand = GetColumnValue(rowData, "Brand", "Brand Name");
                var variantName = GetColumnValue(rowData, "Variant Name", "Variant", "Packing", "Size") ?? "Standard";
                var sku = GetColumnValue(rowData, "SKU", "Item Code", "Product Code");
                var barcode = GetColumnValue(rowData, "Barcode", "EAN", "UPC");
                var unit = GetColumnValue(rowData, "Unit", "UOM") ?? "PCS";
                var hsn = GetColumnValue(rowData, "HSN", "HSN Code");

                decimal? purchasePrice = ParseDecimal(GetColumnValue(rowData, "Purchase Price", "New Purchase Price", "Cost Price", "Cost"));
                decimal? sellingPrice = ParseDecimal(GetColumnValue(rowData, "Selling Price", "New Selling Price", "Rate", "Price"));
                decimal? mrp = ParseDecimal(GetColumnValue(rowData, "MRP", "New MRP", "Maximum Retail Price")) ?? sellingPrice;
                decimal? openingStock = ParseDecimal(GetColumnValue(rowData, "Opening Stock", "Stock", "Quantity", "Qty")) ?? 0;
                decimal? taxRate = ParseDecimal(GetColumnValue(rowData, "Tax Rate", "GST", "GST Rate"));

                var rowErrors = new List<string>();

                // Mandatory Validations
                if (string.IsNullOrWhiteSpace(prodName))
                {
                    rowErrors.Add("Product Name is required.");
                    errors.Add(new ImportErrorLog { TenantId = tenantId, ImportJobId = importJob.Id, RowIndex = rowIndex, ColumnName = "Product Name", ErrorMessage = "Product Name is required." });
                }

                if (!sellingPrice.HasValue || sellingPrice < 0)
                {
                    rowErrors.Add("Valid Selling Price is required.");
                    errors.Add(new ImportErrorLog { TenantId = tenantId, ImportJobId = importJob.Id, RowIndex = rowIndex, ColumnName = "Selling Price", ErrorMessage = "Selling Price cannot be empty or negative." });
                }

                // SKU Duplication checks
                if (!string.IsNullOrWhiteSpace(sku))
                {
                    if (seenSkusInFile.Contains(sku))
                    {
                        rowErrors.Add($"Duplicate SKU '{sku}' found inside the same file.");
                        errors.Add(new ImportErrorLog { TenantId = tenantId, ImportJobId = importJob.Id, RowIndex = rowIndex, ColumnName = "SKU", ErrorMessage = $"Duplicate SKU '{sku}' inside file." });
                    }
                    else
                    {
                        seenSkusInFile.Add(sku);
                    }

                    if (existingSkus.Contains(sku.ToLower()))
                    {
                        rowErrors.Add($"SKU '{sku}' already exists in database (will be updated if enabled).");
                    }
                }

                // Barcode Duplication checks
                if (!string.IsNullOrWhiteSpace(barcode))
                {
                    if (seenBarcodesInFile.Contains(barcode))
                    {
                        rowErrors.Add($"Duplicate Barcode '{barcode}' found inside the same file.");
                        errors.Add(new ImportErrorLog { TenantId = tenantId, ImportJobId = importJob.Id, RowIndex = rowIndex, ColumnName = "Barcode", ErrorMessage = $"Duplicate Barcode '{barcode}' inside file." });
                    }
                    else
                    {
                        seenBarcodesInFile.Add(barcode);
                    }

                    if (existingBarcodes.Contains(barcode.ToLower()))
                    {
                        rowErrors.Add($"Barcode '{barcode}' is already assigned in database.");
                    }
                }

                var isRowValid = rowErrors.Count == 0 || (rowErrors.Count == 1 && rowErrors[0].Contains("will be updated"));
                var stagedRow = new ImportJobRow
                {
                    TenantId = tenantId,
                    ImportJobId = importJob.Id,
                    RowIndex = rowIndex,
                    RawDataJson = JsonSerializer.Serialize(rowData),
                    Status = isRowValid ? "VALID" : "ERROR",
                    ErrorMessage = rowErrors.Any() ? string.Join("; ", rowErrors) : null,
                    StagedProductName = prodName,
                    StagedCategory = category,
                    StagedBrand = brand,
                    StagedVariantName = variantName,
                    StagedSku = sku,
                    StagedBarcode = barcode,
                    StagedUnit = unit,
                    StagedPurchasePrice = purchasePrice,
                    StagedSellingPrice = sellingPrice,
                    StagedMrp = mrp,
                    StagedOpeningStock = openingStock,
                    StagedHsnCode = hsn,
                    StagedTaxRate = taxRate
                };

                stagedRows.Add(stagedRow);
            }
        }

        importJob.TotalRows = stagedRows.Count;
        importJob.ValidRows = stagedRows.Count(r => r.Status == "VALID");
        importJob.ErrorRows = stagedRows.Count(r => r.Status == "ERROR");
        importJob.Status = importJob.ErrorRows > 0 ? ImportStatus.ValidatedWithErrors : ImportStatus.ValidatedReady;

        _context.ImportJobRows.AddRange(stagedRows);
        _context.ImportErrorLogs.AddRange(errors);
        await _context.SaveChangesAsync();

        return await GetJobPreviewAsync(tenantId, importJob.Id);
    }

    public async Task<ImportPreviewDto> GetJobPreviewAsync(Guid tenantId, Guid jobId)
    {
        var job = await _context.ImportJobs
            .Include(j => j.Rows)
            .Include(j => j.Errors)
            .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId);

        if (job == null) throw new KeyNotFoundException("Import job not found.");

        return new ImportPreviewDto
        {
            JobId = job.Id,
            FileName = job.FileName,
            TotalRows = job.TotalRows,
            ValidCount = job.ValidRows,
            ErrorCount = job.ErrorRows,
            Rows = job.Rows.OrderBy(r => r.RowIndex).Take(50).Select(r => new ImportRowPreviewDto
            {
                RowIndex = r.RowIndex,
                Status = r.Status,
                ErrorMessage = r.ErrorMessage,
                ProductName = r.StagedProductName,
                Category = r.StagedCategory,
                Brand = r.StagedBrand,
                VariantName = r.StagedVariantName,
                Sku = r.StagedSku,
                Barcode = r.StagedBarcode,
                Unit = r.StagedUnit,
                PurchasePrice = r.StagedPurchasePrice,
                SellingPrice = r.StagedSellingPrice,
                Mrp = r.StagedMrp,
                OpeningStock = r.StagedOpeningStock,
                HsnCode = r.StagedHsnCode,
                TaxRate = r.StagedTaxRate
            }).ToList(),
            Errors = job.Errors.OrderBy(e => e.RowIndex).Take(50).Select(e => new ImportErrorDetailDto
            {
                RowIndex = e.RowIndex,
                ColumnName = e.ColumnName,
                ErrorMessage = e.ErrorMessage
            }).ToList()
        };
    }

    public async Task<ImportResultDto> ExecuteImportAsync(Guid tenantId, ExecuteImportRequest request, Guid? userId)
    {
        var job = await _context.ImportJobs
            .Include(j => j.Rows)
            .FirstOrDefaultAsync(j => j.Id == request.JobId && j.TenantId == tenantId);

        if (job == null) throw new KeyNotFoundException("Import job not found.");

        var branchId = request.BranchId ?? job.BranchId
            ?? await _context.Branches.Where(b => b.TenantId == tenantId).Select(b => b.Id).FirstOrDefaultAsync();

        var rowsToProcess = job.Rows.Where(r => r.Status == "VALID").OrderBy(r => r.RowIndex).ToList();
        if (!rowsToProcess.Any())
        {
            return new ImportResultDto
            {
                JobId = job.Id,
                Success = false,
                Message = "No valid rows available to import."
            };
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            int productsCreated = 0;
            int variantsCreated = 0;
            int variantsUpdated = 0;
            int ledgerEntriesPosted = 0;

            // Cache Category and Unit dictionaries
            var categories = await _context.Categories.Where(c => c.TenantId == tenantId).ToListAsync();
            var brands = await _context.Brands.Where(b => b.TenantId == tenantId).ToListAsync();
            var units = await _context.Units.Where(u => u.TenantId == tenantId).ToListAsync();
            var taxRates = await _context.TaxRates.Where(t => t.TenantId == tenantId).ToListAsync();

            var defaultUnit = units.FirstOrDefault(u => u.Code == "PCS") ?? units.FirstOrDefault();
            if (defaultUnit == null)
            {
                defaultUnit = new Unit { TenantId = tenantId, Name = "Piece", Code = "PCS", Symbol = "pc" };
                _context.Units.Add(defaultUnit);
                await _context.SaveChangesAsync();
                units.Add(defaultUnit);
            }

            var defaultTax = taxRates.FirstOrDefault(t => t.RatePercentage == 18.0m) ?? taxRates.FirstOrDefault();

            foreach (var row in rowsToProcess)
            {
                // Category resolution
                var categoryName = string.IsNullOrWhiteSpace(row.StagedCategory) ? "General" : row.StagedCategory.Trim();
                var cat = categories.FirstOrDefault(c => c.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase));
                if (cat == null)
                {
                    cat = new Category
                    {
                        TenantId = tenantId,
                        Name = categoryName,
                        Code = $"CAT-{Guid.NewGuid().ToString()[..6].ToUpper()}"
                    };
                    _context.Categories.Add(cat);
                    await _context.SaveChangesAsync();
                    categories.Add(cat);
                }

                // Brand resolution
                Brand? brand = null;
                if (!string.IsNullOrWhiteSpace(row.StagedBrand))
                {
                    brand = brands.FirstOrDefault(b => b.Name.Equals(row.StagedBrand.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (brand == null)
                    {
                        brand = new Brand
                        {
                            TenantId = tenantId,
                            Name = row.StagedBrand.Trim(),
                            Code = $"BRD-{Guid.NewGuid().ToString()[..6].ToUpper()}"
                        };
                        _context.Brands.Add(brand);
                        await _context.SaveChangesAsync();
                        brands.Add(brand);
                    }
                }

                // Unit resolution
                var unitSymbol = string.IsNullOrWhiteSpace(row.StagedUnit) ? "PCS" : row.StagedUnit.Trim();
                var unit = units.FirstOrDefault(u => u.Symbol.Equals(unitSymbol, StringComparison.OrdinalIgnoreCase) ||
                                                     u.Code.Equals(unitSymbol, StringComparison.OrdinalIgnoreCase) ||
                                                     u.Name.Equals(unitSymbol, StringComparison.OrdinalIgnoreCase))
                           ?? defaultUnit;

                // Product resolution
                var productName = row.StagedProductName!.Trim();
                var product = await _context.Products
                    .Include(p => p.Variants)
                    .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Name.ToLower() == productName.ToLower());

                if (product == null)
                {
                    product = new Product
                    {
                        TenantId = tenantId,
                        CategoryId = cat.Id,
                        BrandId = brand?.Id,
                        Name = productName,
                        Code = $"PRD-{Guid.NewGuid().ToString()[..8].ToUpper()}",
                        HsnCode = row.StagedHsnCode
                    };
                    _context.Products.Add(product);
                    await _context.SaveChangesAsync();
                    productsCreated++;
                }

                // Variant resolution
                var sku = string.IsNullOrWhiteSpace(row.StagedSku)
                    ? $"{product.Code}-V{product.Variants.Count + 1}"
                    : row.StagedSku.Trim().ToUpper();

                var variant = await _context.ProductVariants
                    .FirstOrDefaultAsync(v => v.TenantId == tenantId && v.SKU == sku);

                if (variant != null)
                {
                    if (request.UpdateExistingRecords)
                    {
                        variant.SellingPrice = row.StagedSellingPrice ?? variant.SellingPrice;
                        variant.PurchasePrice = row.StagedPurchasePrice ?? variant.PurchasePrice;
                        variant.MRP = row.StagedMrp ?? variant.MRP;
                        variant.VariantName = row.StagedVariantName ?? variant.VariantName;
                        if (!string.IsNullOrWhiteSpace(row.StagedBarcode))
                        {
                            variant.PrimaryBarcode = row.StagedBarcode;
                        }
                        variantsUpdated++;
                    }
                }
                else
                {
                    variant = new ProductVariant
                    {
                        TenantId = tenantId,
                        ProductId = product.Id,
                        VariantName = string.IsNullOrWhiteSpace(row.StagedVariantName) ? "Standard" : row.StagedVariantName,
                        SKU = sku,
                        PrimaryBarcode = row.StagedBarcode,
                        UnitId = unit.Id,
                        TaxRateId = defaultTax?.Id,
                        PurchasePrice = row.StagedPurchasePrice ?? 0,
                        SellingPrice = row.StagedSellingPrice ?? 0,
                        MRP = row.StagedMrp ?? (row.StagedSellingPrice ?? 0),
                        IsActive = true
                    };
                    _context.ProductVariants.Add(variant);
                    await _context.SaveChangesAsync();
                    variantsCreated++;

                    if (!string.IsNullOrWhiteSpace(row.StagedBarcode))
                    {
                        _context.ProductBarcodes.Add(new ProductBarcode
                        {
                            TenantId = tenantId,
                            ProductVariantId = variant.Id,
                            Barcode = row.StagedBarcode,
                            BarcodeType = "EAN13",
                            IsPrimary = true
                        });
                    }
                }

                // Opening Stock Ledger Posting (Section 9 Requirement: Opening stock must be recorded as stock transactions)
                if (row.StagedOpeningStock.HasValue && row.StagedOpeningStock.Value > 0 && branchId != Guid.Empty)
                {
                    var stockQty = row.StagedOpeningStock.Value;

                    var branchStock = await _context.BranchStocks
                        .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.BranchId == branchId && s.ProductVariantId == variant.Id);

                    if (branchStock == null)
                    {
                        branchStock = new BranchStock
                        {
                            TenantId = tenantId,
                            BranchId = branchId,
                            ProductVariantId = variant.Id,
                            CurrentStock = stockQty,
                            LastStockMovementAt = DateTime.UtcNow
                        };
                        _context.BranchStocks.Add(branchStock);
                    }
                    else
                    {
                        branchStock.CurrentStock += stockQty;
                        branchStock.LastStockMovementAt = DateTime.UtcNow;
                    }

                    // Immutable Audit Ledger Record
                    var transactionRecord = new StockTransaction
                    {
                        TenantId = tenantId,
                        BranchId = branchId,
                        ProductVariantId = variant.Id,
                        TransactionType = StockTransactionType.OpeningStock,
                        QuantityIn = stockQty,
                        QuantityOut = 0,
                        BalanceAfter = branchStock.CurrentStock,
                        ReferenceDocument = $"EXCEL-IMPORT-{job.Id.ToString()[..8].ToUpper()}",
                        UserId = userId,
                        TransactionDate = DateTime.UtcNow,
                        Reason = "Initial Opening Stock Import from Excel"
                    };
                    _context.StockTransactions.Add(transactionRecord);
                    ledgerEntriesPosted++;
                }

                row.Status = "IMPORTED";
            }

            job.Status = ImportStatus.Completed;
            job.CompletedAt = DateTime.UtcNow;
            job.SummaryNotes = $"Imported: {productsCreated} products, {variantsCreated} variants created, {variantsUpdated} variants updated, {ledgerEntriesPosted} opening stock ledger records created.";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new ImportResultDto
            {
                JobId = job.Id,
                Success = true,
                ProductsCreated = productsCreated,
                VariantsCreated = variantsCreated,
                VariantsUpdated = variantsUpdated,
                OpeningStockLedgerEntriesPosted = ledgerEntriesPosted,
                RowsSkipped = job.ErrorRows,
                Message = job.SummaryNotes
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Failed to execute import job {JobId}", job.Id);
            job.Status = ImportStatus.Failed;
            await _context.SaveChangesAsync();

            return new ImportResultDto
            {
                JobId = job.Id,
                Success = false,
                Message = $"Import transaction rolled back due to error: {ex.Message}"
            };
        }
    }

    private static List<string[]> GetTemplateRows(ImportType type)
    {
        if (type == ImportType.ProductMaster || type == ImportType.OpeningStock)
        {
            return
            [
                ["Product Name", "Category", "Brand", "Variant Name", "SKU", "Barcode", "Unit", "Purchase Price", "Selling Price", "MRP", "Opening Stock", "HSN Code", "GST Rate"],
                ["Asian Paints Royale Luxury Emulsion", "Interior Emulsion", "Asian Paints", "1 Litre", "ROY-WHT-1L", "8901234001015", "L", "520", "650", "690", "25", "3209", "18"],
                ["MYK Laticrete 315 Polymer Tile Adhesive", "Construction Chemicals & Adhesives", "MYK Arment", "20 kg Bag", "MYK-ADH-20KG", "8906001315201", "KGS", "440", "540", "620", "40", "3824", "18"],
                ["Bostik Two-Component Epoxy Tile Grout", "Construction Chemicals & Adhesives", "Bostik India", "1 kg Combo Pack", "BST-EPX-1KG", "8906002010014", "KGS", "690", "840", "950", "15", "3214", "18"],
                ["Finolex 1.5 sqmm Flameguard House Wire", "Electricals & Cables", "Finolex Cables", "90 Metre Coil", "FIN-15-90M", "8901234003019", "MTR", "1200", "1450", "1600", "20", "8544", "18"],
                ["Ashirvad FlowGuard Plus CPVC Pipe", "Plumbing & Sanitaryware", "Ashirvad Pipes", "1 Inch (3 Metre)", "ASH-CPV-1IN", "8901234004016", "PCS", "340", "430", "495", "30", "3917", "18"]
            ];
        }

        if (type == ImportType.PriceUpdate)
        {
            return
            [
                ["SKU", "Barcode", "Product Name", "New Purchase Price", "New Selling Price", "New MRP"],
                ["ROY-WHT-1L", "8901234001015", "Asian Paints Royale 1L", "530", "660", "700"],
                ["MYK-ADH-20KG", "8906001315201", "MYK Laticrete 315 Tile Adhesive 20kg", "450", "560", "640"]
            ];
        }

        return
        [
            ["SKU", "Barcode", "BarcodeType"],
            ["ROY-WHT-1L", "8901234001015", "EAN13"]
        ];
    }

    public byte[] GenerateTemplateCsv(ImportType type)
    {
        var rows = GetTemplateRows(type);
        var sb = new StringBuilder();
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCsvField)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] GenerateTemplateXlsx(ImportType type)
    {
        var rows = GetTemplateRows(type);
        var numericCols = type switch
        {
            ImportType.ProductMaster or ImportType.OpeningStock => new HashSet<int> { 7, 8, 9, 10, 12 },
            ImportType.PriceUpdate => new HashSet<int> { 3, 4, 5 },
            _ => new HashSet<int>()
        };

        var sheetName = type switch
        {
            ImportType.OpeningStock => "Opening_Stock",
            ImportType.PriceUpdate => "Price_Update",
            _ => "Items_Import"
        };

        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(archive, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "</Types>");

            WriteZipEntry(archive, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>");

            WriteZipEntry(archive, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>");

            WriteZipEntry(archive, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                $"<sheets><sheet name=\"{EscapeXml(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                "</workbook>");

            WriteZipEntry(archive, "xl/styles.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                "<fonts count=\"2\">" +
                "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
                "</fonts>" +
                "<fills count=\"3\">" +
                "<fill><patternFill patternType=\"none\"/></fill>" +
                "<fill><patternFill patternType=\"gray125\"/></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1E3A8A\"/></patternFill></fill>" +
                "</fills>" +
                "<borders count=\"2\">" +
                "<border><left/><right/><top/><bottom/><diagonal/></border>" +
                "<border><left style=\"thin\"><color rgb=\"FFD1D5DB\"/></left><right style=\"thin\"><color rgb=\"FFD1D5DB\"/></right><top style=\"thin\"><color rgb=\"FFD1D5DB\"/></top><bottom style=\"thin\"><color rgb=\"FFD1D5DB\"/></bottom></border>" +
                "</borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                "<cellXfs count=\"3\">" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\"/>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\"/>" +
                "</cellXfs>" +
                "</styleSheet>");

            WriteZipEntry(archive, "xl/worksheets/sheet1.xml", BuildSheetXml(rows, numericCols));
        }

        return ms.ToArray();
    }

    private static string BuildSheetXml(List<string[]> rows, HashSet<int> numericCols)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");

        var colCount = rows.Count > 0 ? rows[0].Length : 0;
        if (colCount > 0)
        {
            sb.Append("<cols>");
            for (int c = 0; c < colCount; c++)
            {
                var width = c switch
                {
                    0 or 1 => 34,
                    2 or 3 => 22,
                    4 or 5 => 18,
                    _ => 15
                };
                sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{width}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        for (int r = 0; r < rows.Count; r++)
        {
            int rowNum = r + 1;
            int styleId = r == 0 ? 1 : 2;
            sb.Append($"<row r=\"{rowNum}\">");
            var row = rows[r];
            for (int c = 0; c < row.Length; c++)
            {
                string cellRef = $"{(char)('A' + c)}{rowNum}";
                string val = row[c] ?? string.Empty;
                if (r > 0 && numericCols.Contains(c) && decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out _))
                {
                    sb.Append($"<c r=\"{cellRef}\" s=\"{styleId}\"><v>{EscapeXml(val)}</v></c>");
                }
                else
                {
                    sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\" s=\"{styleId}\"><is><t>{EscapeXml(val)}</t></is></c>");
                }
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData></worksheet>");
        return sb.ToString();
    }

    private static void WriteZipEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string EscapeXml(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    private static string EscapeCsvField(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }

    private static string? GetColumnValue(Dictionary<string, string?> dict, params string[] possibleNames)
    {
        foreach (var name in possibleNames)
        {
            if (dict.TryGetValue(name, out var val) && !string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }
        return null;
    }

    private static decimal? ParseDecimal(string? val)
    {
        if (string.IsNullOrWhiteSpace(val)) return null;
        val = val.Replace("₹", "").Replace(",", "").Trim();
        return decimal.TryParse(val, out var res) ? res : null;
    }
}
