using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Sales;

public class Estimate : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PreparedByUserId { get; set; }
    public string? PreparedByUserName { get; set; }

    public string EstimateNumber { get; set; } = string.Empty;
    public string FinancialYear { get; set; } = "2026-27";
    public DateTime EstimateDate { get; set; } = DateTime.UtcNow;
    public DateTime ValidUntil { get; set; } = DateTime.UtcNow.AddDays(15);
    public EstimateStatus Status { get; set; } = EstimateStatus.Draft;

    public string? ReferenceNumber { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? CustomerNotes { get; set; }

    // Seller Identity Snapshot
    public string? SellerLegalName { get; set; }
    public string? SellerTradeName { get; set; }
    public string? SellerGstin { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerCity { get; set; }
    public string? SellerState { get; set; }
    public string? SellerStateCode { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerEmail { get; set; }

    // Customer Snapshot
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerState { get; set; }
    public string? CustomerStateCode { get; set; }
    public string? CustomerVerificationStatusSnapshot { get; set; }

    // Financials (Computed via shared GST calculation engine)
    public DocumentType TaxMode { get; set; } = DocumentType.GstTaxInvoice;
    public bool IsTaxInclusivePricing { get; set; } = true;
    public bool IsInterState { get; set; } = false;
    public decimal SubTotal { get; set; } = 0.00m;
    public decimal ItemDiscountTotal { get; set; } = 0.00m;
    public decimal OverallDiscountPercentage { get; set; } = 0.00m;
    public decimal OverallDiscountAmount { get; set; } = 0.00m;
    public decimal TotalDiscountAmount { get; set; } = 0.00m;
    public decimal TaxableAmount { get; set; } = 0.00m;
    public decimal CgstAmount { get; set; } = 0.00m;
    public decimal SgstAmount { get; set; } = 0.00m;
    public decimal IgstAmount { get; set; } = 0.00m;
    public decimal TotalTaxAmount { get; set; } = 0.00m;
    public decimal OtherCharges { get; set; } = 0.00m;
    public string? OtherChargesDescription { get; set; }
    public decimal RoundOffAmount { get; set; } = 0.00m;
    public decimal GrandTotal { get; set; } = 0.00m;

    // Lifecycle & Conversion Audit
    public DateTime? SentAt { get; set; }
    public string? SentSnapshotJson { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public Guid? AcceptedByUserId { get; set; }
    public DateTime? RejectedAt { get; set; }
    public Guid? RejectedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ExpiredAt { get; set; }

    public DateTime? ConvertedAt { get; set; }
    public Guid? ConvertedByUserId { get; set; }
    public Guid? ConvertedSaleId { get; set; }
    public string? ConvertedInvoiceNumber { get; set; }

    public int Version { get; set; } = 1;

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
    public User? PreparedByUser { get; set; }
    public Sale? ConvertedSale { get; set; }
    public ICollection<EstimateItem> Items { get; set; } = new List<EstimateItem>();
    public ICollection<EstimateStatusHistory> StatusHistories { get; set; } = new List<EstimateStatusHistory>();
}

public class EstimateItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid EstimateId { get; set; }
    public Guid ProductVariantId { get; set; }

    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? HsnCode { get; set; }
    public string? Description { get; set; }
    public string UnitName { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1.00m;
    public decimal UnitPrice { get; set; } = 0.00m;
    public decimal CatalogUnitPriceSnapshot { get; set; } = 0.00m;
    public decimal DiscountPercentage { get; set; } = 0.00m;
    public decimal DiscountAmount { get; set; } = 0.00m;

    public Guid? TaxRateId { get; set; }
    public decimal TaxRatePercentage { get; set; } = 0.00m;
    public decimal CgstPercentage { get; set; } = 0.00m;
    public decimal SgstPercentage { get; set; } = 0.00m;
    public decimal IgstPercentage { get; set; } = 0.00m;

    public decimal TaxableAmount { get; set; } = 0.00m;
    public decimal CgstAmount { get; set; } = 0.00m;
    public decimal SgstAmount { get; set; } = 0.00m;
    public decimal IgstAmount { get; set; } = 0.00m;
    public decimal TotalTaxAmount { get; set; } = 0.00m;
    public decimal LineTotal { get; set; } = 0.00m;

    public Estimate? Estimate { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class EstimateStatusHistory : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid EstimateId { get; set; }
    public EstimateStatus? FromStatus { get; set; }
    public EstimateStatus ToStatus { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public string? ChangedByUserName { get; set; }
    public string? ReasonOrNotes { get; set; }
    public string? SnapshotJson { get; set; }

    public Estimate? Estimate { get; set; }
}
