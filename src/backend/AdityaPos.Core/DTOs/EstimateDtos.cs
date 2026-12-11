using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class EstimateItemRequest
{
    public Guid ProductVariantId { get; set; }
    public string? Description { get; set; }
    public decimal Quantity { get; set; } = 1.00m;
    public decimal UnitPrice { get; set; } = 0.00m;
    public decimal DiscountPercentage { get; set; } = 0.00m;
    public decimal DiscountAmount { get; set; } = 0.00m;
}

public class CreateOrUpdateEstimateRequest
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTime? EstimateDate { get; set; }
    public DateTime? ValidUntil { get; set; }
    public DocumentType TaxMode { get; set; } = DocumentType.GstTaxInvoice;
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerState { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? CustomerNotes { get; set; }
    public decimal OverallDiscountPercentage { get; set; } = 0.00m;
    public decimal OverallDiscountAmount { get; set; } = 0.00m;
    public decimal OtherCharges { get; set; } = 0.00m;
    public string? OtherChargesDescription { get; set; }
    public List<EstimateItemRequest> Items { get; set; } = new();
}

public class EstimateActionRequest
{
    public string? ReasonOrNotes { get; set; }
}

public class ConvertEstimateToInvoiceRequest
{
    public PaymentMethodType PrimaryPaymentMethod { get; set; } = PaymentMethodType.Cash;
    public decimal PaidAmount { get; set; } = 0.00m;
    public List<SalePaymentRequest>? Payments { get; set; }
    public bool ConfirmWithWarnings { get; set; } = false;
    public bool UseCurrentCatalogPrices { get; set; } = false;
    public DateTime? DueDate { get; set; }
    public string? Notes { get; set; }
    public string? IdempotencyKey { get; set; }
}

public class EstimateItemDto
{
    public Guid Id { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? HsnCode { get; set; }
    public string? Description { get; set; }
    public string UnitName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal CatalogUnitPriceSnapshot { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public decimal CgstPercentage { get; set; }
    public decimal SgstPercentage { get; set; }
    public decimal IgstPercentage { get; set; }

    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}

public class EstimateStatusHistoryDto
{
    public Guid Id { get; set; }
    public EstimateStatus? FromStatus { get; set; }
    public string? FromStatusName { get; set; }
    public EstimateStatus ToStatus { get; set; }
    public string ToStatusName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? ChangedByUserName { get; set; }
    public string? ReasonOrNotes { get; set; }
}

public class EstimateDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string? BranchCode { get; set; }
    public string? BranchAddress { get; set; }
    public string? BranchCity { get; set; }
    public string? BranchState { get; set; }
    public string? BranchStateCode { get; set; }
    public string? BranchPincode { get; set; }
    public string? BranchPhone { get; set; }
    public string? BranchEmail { get; set; }

    public string? CompanyLegalName { get; set; }
    public string? CompanyTradeName { get; set; }
    public string? CompanyGstin { get; set; }
    public string? CompanyAddress { get; set; }

    public string EstimateNumber { get; set; } = string.Empty;
    public string FinancialYear { get; set; } = string.Empty;
    public DateTime EstimateDate { get; set; }
    public DateTime ValidUntil { get; set; }
    public EstimateStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public bool IsExpired { get; set; }

    public Guid? PreparedByUserId { get; set; }
    public string? PreparedByUserName { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerState { get; set; }
    public string? CustomerStateCode { get; set; }
    public string? CustomerVerificationStatusSnapshot { get; set; }

    public string? ReferenceNumber { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? CustomerNotes { get; set; }

    public DocumentType TaxMode { get; set; }
    public bool IsTaxInclusivePricing { get; set; }
    public bool IsInterState { get; set; }
    public decimal SubTotal { get; set; }
    public decimal ItemDiscountTotal { get; set; }
    public decimal OverallDiscountPercentage { get; set; }
    public decimal OverallDiscountAmount { get; set; }
    public decimal TotalDiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal OtherCharges { get; set; }
    public string? OtherChargesDescription { get; set; }
    public decimal RoundOffAmount { get; set; }
    public decimal GrandTotal { get; set; }

    public DateTime? SentAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ExpiredAt { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public Guid? ConvertedSaleId { get; set; }
    public string? ConvertedInvoiceNumber { get; set; }

    public List<EstimateItemDto> Items { get; set; } = new();
    public List<EstimateStatusHistoryDto> StatusHistories { get; set; } = new();
}

public class EstimateSummaryDto
{
    public int TotalEstimates { get; set; }
    public int DraftCount { get; set; }
    public int SentCount { get; set; }
    public int AcceptedCount { get; set; }
    public int RejectedCount { get; set; }
    public int ExpiredCount { get; set; }
    public int ConvertedCount { get; set; }
    public decimal TotalEstimateValue { get; set; }
    public decimal ConvertedEstimateValue { get; set; }
}

public class EstimatePagedResponseDto
{
    public List<EstimateDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public EstimateSummaryDto Summary { get; set; } = new();
}

public class EstimateConversionLineCheckDto
{
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal RequestedQuantity { get; set; }
    public decimal AvailableBranchStock { get; set; }
    public bool IsStockSufficient { get; set; }
    public decimal EstimateUnitPrice { get; set; }
    public decimal CurrentUnitPrice { get; set; }
    public bool HasPriceChanged { get; set; }
    public decimal EstimateTaxRate { get; set; }
    public decimal CurrentTaxRate { get; set; }
    public bool HasTaxChanged { get; set; }
}

public class EstimateConversionPreviewDto
{
    public Guid EstimateId { get; set; }
    public string EstimateNumber { get; set; } = string.Empty;
    public bool CanConvert { get; set; }
    public bool IsExpired { get; set; }
    public bool HasPriceChanges { get; set; }
    public bool HasTaxChanges { get; set; }
    public bool HasInsufficientStock { get; set; }
    public List<string> Warnings { get; set; } = new();
    public decimal EstimateGrandTotal { get; set; }
    public decimal CurrentPricesGrandTotal { get; set; }
    public List<EstimateConversionLineCheckDto> LineChecks { get; set; } = new();
}

public class EstimateCustomerReportRowDto
{
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerGstin { get; set; }
    public int EstimateCount { get; set; }
    public int AcceptedCount { get; set; }
    public int ConvertedCount { get; set; }
    public decimal TotalValue { get; set; }
    public decimal ConvertedValue { get; set; }
}

public class EstimateBranchReportRowDto
{
    public Guid BranchId { get; set; }
    public string BranchCode { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public int EstimateCount { get; set; }
    public int ConvertedCount { get; set; }
    public decimal TotalValue { get; set; }
    public decimal ConvertedValue { get; set; }
}

public class EstimateStatusReportRowDto
{
    public EstimateStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalValue { get; set; }
}

public class EstimateConversionReportRowDto
{
    public Guid EstimateId { get; set; }
    public string EstimateNumber { get; set; } = string.Empty;
    public DateTime EstimateDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public decimal EstimateTotal { get; set; }
    public string? ConvertedInvoiceNumber { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public decimal InvoiceGrandTotal { get; set; }
}

public class EstimateReportsDto
{
    public EstimateSummaryDto Summary { get; set; } = new();
    public List<EstimateDto> Register { get; set; } = new();
    public List<EstimateCustomerReportRowDto> ByCustomer { get; set; } = new();
    public List<EstimateBranchReportRowDto> ByBranch { get; set; } = new();
    public List<EstimateStatusReportRowDto> ByStatus { get; set; } = new();
    public List<EstimateConversionReportRowDto> ConversionReport { get; set; } = new();
    public List<EstimateDto> PendingFollowUp { get; set; } = new();
    public List<EstimateDto> ExpiringEstimates { get; set; } = new();
}
