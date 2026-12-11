using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Import;

public enum ImportType
{
    ProductMaster = 1,
    OpeningStock = 2,
    PriceUpdate = 3,
    Barcodes = 4,
    Customers = 5,
    Suppliers = 6
}

public enum ImportStatus
{
    Uploaded = 1,
    Validating = 2,
    ValidatedWithErrors = 3,
    ValidatedReady = 4,
    Processing = 5,
    Completed = 6,
    Failed = 7
}

public class ImportJob : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; } // Required for Opening Stock imports
    public ImportType Type { get; set; } = ImportType.ProductMaster;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public ImportStatus Status { get; set; } = ImportStatus.Uploaded;
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int ErrorRows { get; set; }
    public bool UpdateExistingRecords { get; set; } = false;
    public Guid? CreatedByUserId { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? SummaryNotes { get; set; }

    public ICollection<ImportJobRow> Rows { get; set; } = new List<ImportJobRow>();
    public ICollection<ImportErrorLog> Errors { get; set; } = new List<ImportErrorLog>();
}

public class ImportJobRow : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ImportJobId { get; set; }
    public int RowIndex { get; set; }
    public string RawDataJson { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING"; // "PENDING", "VALID", "ERROR", "IMPORTED"
    public string? ErrorMessage { get; set; }

    // Staging extracted fields
    public string? StagedProductName { get; set; }
    public string? StagedCategory { get; set; }
    public string? StagedBrand { get; set; }
    public string? StagedVariantName { get; set; }
    public string? StagedSku { get; set; }
    public string? StagedBarcode { get; set; }
    public string? StagedUnit { get; set; }
    public decimal? StagedPurchasePrice { get; set; }
    public decimal? StagedSellingPrice { get; set; }
    public decimal? StagedMrp { get; set; }
    public decimal? StagedOpeningStock { get; set; }
    public string? StagedHsnCode { get; set; }
    public decimal? StagedTaxRate { get; set; }

    public ImportJob? ImportJob { get; set; }
}

public class ImportErrorLog : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ImportJobId { get; set; }
    public int RowIndex { get; set; }
    public string? ColumnName { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string Severity { get; set; } = "ERROR"; // "ERROR", "WARNING"

    public ImportJob? ImportJob { get; set; }
}
