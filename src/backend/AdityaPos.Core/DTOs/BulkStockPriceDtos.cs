namespace AdityaPos.Core.DTOs;

public class BulkStockPriceImportResultDto
{
    public int TotalRows { get; set; }
    public int CreatedProductsCount { get; set; }
    public int UpdatedPricesCount { get; set; }
    public int UpdatedQtyCount { get; set; }
    public int SkippedRowsCount { get; set; }
    public int ErrorCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string SummaryMessage { get; set; } = string.Empty;
}
