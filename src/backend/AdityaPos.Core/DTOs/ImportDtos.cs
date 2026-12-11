using AdityaPos.Core.Entities.Import;

namespace AdityaPos.Core.DTOs;

public class ImportJobSummaryDto
{
    public Guid Id { get; set; }
    public ImportType Type { get; set; }
    public string FileName { get; set; } = string.Empty;
    public ImportStatus Status { get; set; }
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int ErrorRows { get; set; }
    public bool UpdateExistingRecords { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? SummaryNotes { get; set; }
}

public class ImportPreviewDto
{
    public Guid JobId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int ValidCount { get; set; }
    public int ErrorCount { get; set; }
    public List<ImportRowPreviewDto> Rows { get; set; } = new();
    public List<ImportErrorDetailDto> Errors { get; set; } = new();
}

public class ImportRowPreviewDto
{
    public int RowIndex { get; set; }
    public string Status { get; set; } = "VALID"; // "VALID", "ERROR"
    public string? ErrorMessage { get; set; }
    public string? ProductName { get; set; }
    public string? Category { get; set; }
    public string? Brand { get; set; }
    public string? VariantName { get; set; }
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? Unit { get; set; }
    public decimal? PurchasePrice { get; set; }
    public decimal? SellingPrice { get; set; }
    public decimal? Mrp { get; set; }
    public decimal? OpeningStock { get; set; }
    public string? HsnCode { get; set; }
    public decimal? TaxRate { get; set; }
}

public class ImportErrorDetailDto
{
    public int RowIndex { get; set; }
    public string? ColumnName { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

public class ExecuteImportRequest
{
    public Guid JobId { get; set; }
    public bool UpdateExistingRecords { get; set; } = false;
    public Guid? BranchId { get; set; } // Target branch for opening stock ledger
}

public class ImportResultDto
{
    public Guid JobId { get; set; }
    public bool Success { get; set; }
    public int ProductsCreated { get; set; }
    public int VariantsCreated { get; set; }
    public int VariantsUpdated { get; set; }
    public int OpeningStockLedgerEntriesPosted { get; set; }
    public int RowsSkipped { get; set; }
    public string Message { get; set; } = string.Empty;
}
