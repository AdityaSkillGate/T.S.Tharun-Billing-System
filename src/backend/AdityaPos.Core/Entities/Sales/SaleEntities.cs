using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Sales;

public class Customer : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty; // Customer Display Name
    public string? LegalName { get; set; }
    public string? TradeName { get; set; }
    public CustomerType CustomerType { get; set; } = CustomerType.UnregisteredRetail;
    public string? ContactPerson { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? GSTIN { get; set; }
    public string? RegisteredAddress { get; set; }
    public string? Address { get; set; } // Primary Billing Address (preserved for backward compatibility)
    public string? DeliveryAddress { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; }
    public string? Pincode { get; set; }
    public decimal CreditLimit { get; set; } = 0.00m;
    public decimal OutstandingBalance { get; set; } = 0.00m;
    public int CreditDays { get; set; } = 30;
    public bool IsCreditBlocked { get; set; } = false;
    public bool IsWalkIn { get; set; } = false;
    public bool IsActive { get; set; } = true;

    // GSTIN Verification Metadata (Phase 13)
    public string? GSTINStatus { get; set; }
    public string? TaxpayerType { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public DateTime? CancellationDate { get; set; }
    public DateTime? LastVerifiedAt { get; set; }
    public string? LastVerificationResult { get; set; }
    public string? LastVerificationSource { get; set; }
    public GstinVerificationStatus VerificationStatus { get; set; } = GstinVerificationStatus.NotYetVerified;

    public Company? Company { get; set; }
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<CustomerReceivableLedger> LedgerEntries { get; set; } = new List<CustomerReceivableLedger>();
    public ICollection<CustomerPayment> Payments { get; set; } = new List<CustomerPayment>();
    public ICollection<CustomerGstinVerificationHistory> GstinVerifications { get; set; } = new List<CustomerGstinVerificationHistory>();
}

public class Sale : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CounterId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DocumentType DocumentType { get; set; } = DocumentType.GstTaxInvoice;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public SaleStatus Status { get; set; } = SaleStatus.Completed;

    // Snapshot of Seller (Company) Legal Identity at invoice issuance time
    public string? SellerLegalName { get; set; }
    public string? SellerTradeName { get; set; }
    public string? SellerGstin { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerCity { get; set; }
    public string? SellerState { get; set; }
    public string? SellerStateCode { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerEmail { get; set; }

    // Snapshot of Customer Details at invoice time
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerVerificationStatusSnapshot { get; set; }

    // Financial calculations
    public decimal SubTotal { get; set; } = 0.00m;
    public decimal ItemDiscountTotal { get; set; } = 0.00m;
    public decimal BillDiscountPercentage { get; set; } = 0.00m;
    public decimal BillDiscountAmount { get; set; } = 0.00m;
    public decimal TotalDiscountAmount { get; set; } = 0.00m;
    public decimal TaxableAmount { get; set; } = 0.00m;
    public decimal CgstAmount { get; set; } = 0.00m;
    public decimal SgstAmount { get; set; } = 0.00m;
    public decimal IgstAmount { get; set; } = 0.00m;
    public decimal TotalTaxAmount { get; set; } = 0.00m;
    public decimal RoundOffAmount { get; set; } = 0.00m;
    public decimal GrandTotal { get; set; } = 0.00m;
    public decimal PaidAmount { get; set; } = 0.00m;
    public decimal ChangeGiven { get; set; } = 0.00m;
    public decimal BalanceDue { get; set; } = 0.00m;

    public PaymentMethodType PrimaryPaymentMethod { get; set; } = PaymentMethodType.Cash;
    public string? Notes { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(64)]
    public string? EWayBillNumber { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(160)]
    public string? VehicleDetails { get; set; }

    // Cancellation audit
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    // Accounts Receivable tracking & Credit Limit override audit
    public DateTime? DueDate { get; set; }
    public bool IsCreditLimitOverridden { get; set; } = false;
    public Guid? CreditLimitOverrideUserId { get; set; }
    public string? CreditLimitOverrideReason { get; set; }
    public DateTime? CreditLimitOverrideAt { get; set; }

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Counter? Counter { get; set; }
    public User? User { get; set; }
    public Customer? Customer { get; set; }

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    public ICollection<SalePayment> Payments { get; set; } = new List<SalePayment>();
    public ICollection<SalesReturn> Returns { get; set; } = new List<SalesReturn>();
    public ICollection<PaymentAllocation> PaymentAllocations { get; set; } = new List<PaymentAllocation>();
    public ICollection<CustomerReceivableLedger> LedgerEntries { get; set; } = new List<CustomerReceivableLedger>();
}

public class SaleItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    public Guid ProductVariantId { get; set; }

    // Historical product snapshot
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? HsnCode { get; set; }
    public string UnitName { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1.00m;
    public decimal UnitPrice { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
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

    public Sale? Sale { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class SalePayment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Cash;
    public decimal Amount { get; set; } = 0.00m;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }

    public Sale? Sale { get; set; }
}

public class SalesReturn : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CounterId { get; set; }
    public Guid? UserId { get; set; }
    public Guid OriginalSaleId { get; set; }
    public string OriginalInvoiceNumber { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerPhone { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;

    public SalesReturnSettlementType SettlementType { get; set; } = SalesReturnSettlementType.Refund;
    public Guid? ExchangeSaleId { get; set; }
    public string? ExchangeInvoiceNumber { get; set; }

    public decimal RefundAmount { get; set; } = 0.00m;
    public decimal ExchangeAmount { get; set; } = 0.00m;
    public decimal NetSettlementAmount { get; set; } = 0.00m;
    public ReturnSettlementDirection SettlementDirection { get; set; } = ReturnSettlementDirection.RefundToCustomer;

    public PaymentMethodType RefundPaymentMethod { get; set; } = PaymentMethodType.Cash;
    public string? PaymentReference { get; set; }
    public string? PaymentDetails { get; set; }
    public string Reason { get; set; } = string.Empty;

    public decimal ReturnItemsTaxable { get; set; } = 0.00m;
    public decimal ReturnItemsCgst { get; set; } = 0.00m;
    public decimal ReturnItemsSgst { get; set; } = 0.00m;
    public decimal ReturnItemsIgst { get; set; } = 0.00m;
    public decimal ReturnItemsTotalTax { get; set; } = 0.00m;

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Sale? OriginalSale { get; set; }
    public Sale? ExchangeSale { get; set; }
    public Customer? Customer { get; set; }
    public User? User { get; set; }

    public ICollection<SalesReturnItem> Items { get; set; } = new List<SalesReturnItem>();
}

public class SalesReturnItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SalesReturnId { get; set; }
    public Guid? SaleItemId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? HsnCode { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1.00m;
    public decimal UnitPrice { get; set; } = 0.00m;
    public decimal TaxRatePercentage { get; set; } = 0.00m;
    public decimal TaxableAmount { get; set; } = 0.00m;
    public decimal CgstAmount { get; set; } = 0.00m;
    public decimal SgstAmount { get; set; } = 0.00m;
    public decimal IgstAmount { get; set; } = 0.00m;
    public decimal TotalTaxAmount { get; set; } = 0.00m;
    public decimal RefundAmount { get; set; } = 0.00m;

    public SalesReturn? SalesReturn { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class InvoiceSequence : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string Prefix { get; set; } = "INV";
    public string FinancialYear { get; set; } = "2026-27";
    public int CurrentNumber { get; set; } = 0;

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
}

public class CustomerReceivableLedger : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? CustomerPaymentId { get; set; }
    public Guid? SalesReturnId { get; set; }
    public ReceivableEntryType EntryType { get; set; }
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; } = 0.00m;
    public decimal CreditAmount { get; set; } = 0.00m;
    public decimal RunningBalance { get; set; } = 0.00m;
    public string Description { get; set; } = string.Empty;
    public Guid? CreatedByUserId { get; set; }

    public Customer? Customer { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Sale? Sale { get; set; }
    public CustomerPayment? CustomerPayment { get; set; }
    public SalesReturn? SalesReturn { get; set; }
    public User? CreatedByUser { get; set; }
}

public class CustomerPayment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; } = 0.00m;
    public decimal AllocatedAmount { get; set; } = 0.00m;
    public decimal UnallocatedAmount { get; set; } = 0.00m;
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Cash;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public CustomerPaymentStatus Status { get; set; } = CustomerPaymentStatus.Active;
    public Guid? ReceivedByUserId { get; set; }

    // Reversal audit
    public DateTime? ReversedAt { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public string? ReversalReason { get; set; }

    public Customer? Customer { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public User? ReceivedByUser { get; set; }
    public User? ReversedByUser { get; set; }

    public ICollection<PaymentAllocation> Allocations { get; set; } = new List<PaymentAllocation>();
    public ICollection<CustomerReceivableLedger> LedgerEntries { get; set; } = new List<CustomerReceivableLedger>();
}

public class PaymentAllocation : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CustomerPaymentId { get; set; }
    public Guid SaleId { get; set; }
    public decimal AllocatedAmount { get; set; } = 0.00m;
    public DateTime AllocationDate { get; set; } = DateTime.UtcNow;
    public bool IsReversed { get; set; } = false;
    public DateTime? ReversedAt { get; set; }

    public CustomerPayment? CustomerPayment { get; set; }
    public Sale? Sale { get; set; }
}
