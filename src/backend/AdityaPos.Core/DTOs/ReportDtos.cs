namespace AdityaPos.Core.DTOs;

public class OwnerDashboardMetricsDto
{
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }

    // Sales KPIs
    public decimal TodaySales { get; set; }
    public decimal YesterdaySales { get; set; }
    public decimal MonthSales { get; set; }
    public int TodayInvoicesCount { get; set; }
    public int MonthInvoicesCount { get; set; }
    public decimal TodayDiscounts { get; set; }
    public decimal MonthDiscounts { get; set; }
    public decimal TodaySalesReturns { get; set; }

    // Purchasing & Financial KPIs
    public decimal MonthPurchases { get; set; }
    public decimal MonthGrossProfit { get; set; }
    public decimal MonthGrossMarginPercentage { get; set; }
    public decimal TotalStockValueAtCost { get; set; }
    public decimal TotalStockValueAtRetail { get; set; }
    public decimal CustomerOutstandingReceivable { get; set; }
    public decimal SupplierOutstandingPayable { get; set; }

    // Stock Counts
    public int LowStockItemsCount { get; set; }
    public int OutOfStockItemsCount { get; set; }
    public int TotalActiveProductsCount { get; set; }

    // Visual Stock Movement Bars (e.g. Green: Stock In, Red: Stock Out, Blue: Current Stock)
    public List<StockMovementBarDto> TopStockMovements { get; set; } = new();

    // Chart Series
    public List<DailySalesPointDto> DailySalesTrend { get; set; } = new();
    public List<CategorySalesDistributionDto> CategorySales { get; set; } = new();
    public List<TopSellingProductDto> TopSellingProducts { get; set; } = new();
    public List<PaymentMethodShareDto> PaymentMethodShares { get; set; } = new();
}

public class StockMovementBarDto
{
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal StockInQuantity { get; set; }
    public decimal StockOutQuantity { get; set; }
    public decimal CurrentStockQuantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public string Status { get; set; } = "Healthy"; // Healthy, LowStock, OutOfStock
}

public class DailySalesPointDto
{
    public string Date { get; set; } = string.Empty; // "YYYY-MM-DD"
    public string DayName { get; set; } = string.Empty; // "Mon", "Tue"
    public decimal Revenue { get; set; }
    public int InvoicesCount { get; set; }
}

public class CategorySalesDistributionDto
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal TotalRevenue { get; set; }
    public decimal UnitsSold { get; set; }
    public decimal PercentageShare { get; set; }
}

public class TopSellingProductDto
{
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal UnitsSold { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal GrossProfit { get; set; }
}

public class PaymentMethodShareDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int TransactionCount { get; set; }
    public decimal PercentageShare { get; set; }
}

public class SalesReportFilterRequest
{
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? DocumentType { get; set; } // 1=GST, 2=Non-GST
    public string? Search { get; set; }
}

public class SalesReportRowDto
{
    public Guid SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string? CompanyName { get; set; }
    public string? CompanyGstin { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}

public class InventoryValuationReportRowDto
{
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal PurchaseCost { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal TotalCostValue { get; set; }
    public decimal TotalRetailValue { get; set; }
    public decimal PotentialGrossProfit { get; set; }
}

public class GstSummaryReportDto
{
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public decimal TotalTaxableAmount { get; set; }
    public decimal TotalCgstAmount { get; set; }
    public decimal TotalSgstAmount { get; set; }
    public decimal TotalIgstAmount { get; set; }
    public decimal TotalTaxCollected { get; set; }
    public decimal TotalInvoiceAmount { get; set; }
    public int TotalInvoices { get; set; }
    public List<HsnTaxSummaryDto> HsnSummaries { get; set; } = new();
}

public class HsnTaxSummaryDto
{
    public string HsnCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal RatePercentage { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTax { get; set; }
}

public class OutstandingReportDto
{
    public decimal TotalReceivableFromCustomers { get; set; }
    public decimal TotalPayableToSuppliers { get; set; }
    public List<CustomerOutstandingDto> CustomersDue { get; set; } = new();
    public List<SupplierOutstandingDto> SuppliersDue { get; set; } = new();
}

public class CustomerOutstandingDto
{
    public Guid CustomerId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal BalanceDue { get; set; }
    public decimal CreditLimit { get; set; }
}

public class SupplierOutstandingDto
{
    public Guid SupplierId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal BalanceDue { get; set; }
    public int CreditPeriodDays { get; set; }
}
