using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class CheckoutSaleRequest
{
    public Guid BranchId { get; set; }
    public Guid? CounterId { get; set; }
    public Guid? CustomerId { get; set; }
    public DocumentType DocumentType { get; set; } = DocumentType.GstTaxInvoice;
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerVerificationStatusSnapshot { get; set; }
    public decimal BillDiscountPercentage { get; set; } = 0.00m;
    public decimal BillDiscountAmount { get; set; } = 0.00m;
    public PaymentMethodType PrimaryPaymentMethod { get; set; } = PaymentMethodType.Cash;
    public decimal PaidAmount { get; set; } = 0.00m;
    public string? Notes { get; set; }
    public string? EWayBillNumber { get; set; }
    public string? VehicleDetails { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsCreditLimitOverride { get; set; } = false;
    public Guid? CreditLimitOverrideUserId { get; set; }
    public string? CreditLimitOverrideReason { get; set; }
    public List<CheckoutSaleItemRequest> Items { get; set; } = new();
    public List<SalePaymentRequest>? Payments { get; set; }
}

public class CheckoutSaleItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal Quantity { get; set; } = 1.00m;
    public decimal UnitPrice { get; set; } = 0.00m;
    public decimal DiscountPercentage { get; set; } = 0.00m;
    public decimal DiscountAmount { get; set; } = 0.00m;
}

public class SalePaymentRequest
{
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Cash;
    public decimal Amount { get; set; } = 0.00m;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public class SaleDto
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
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
    public string? CompanyPan { get; set; }
    public string? CompanyAddress { get; set; }
    public string? CompanyPhone { get; set; }
    public string? CompanyEmail { get; set; }
    public string? CompanyStateCode { get; set; }

    public Guid? CounterId { get; set; }
    public string? CounterName { get; set; }
    public Guid UserId { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerLegalName { get; set; }
    public string? CustomerTradeName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string? CustomerDeliveryAddress { get; set; }
    public string? CustomerVerificationStatusSnapshot { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DocumentType DocumentType { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public SaleStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;

    public decimal SubTotal { get; set; }
    public decimal ItemDiscountTotal { get; set; }
    public decimal BillDiscountPercentage { get; set; }
    public decimal BillDiscountAmount { get; set; }
    public decimal TotalDiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal RoundOffAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal ChangeGiven { get; set; }
    public decimal BalanceDue { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal RemainingBalanceDue { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsCreditLimitOverridden { get; set; }
    public Guid? CreditLimitOverrideUserId { get; set; }
    public string? CreditLimitOverrideReason { get; set; }
    public DateTime? CreditLimitOverrideAt { get; set; }

    public PaymentMethodType PrimaryPaymentMethod { get; set; }
    public string PrimaryPaymentMethodName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? EWayBillNumber { get; set; }
    public string? VehicleDetails { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    // Return / Exchange aggregates (populated for bill print & return screen)
    public decimal ReturnedAmount { get; set; }
    public decimal NetActiveTotal { get; set; }

    public List<SaleItemDto> Items { get; set; } = new();
    public List<SalePaymentDto> Payments { get; set; } = new();
    public List<SalesReturnSummaryDto> Returns { get; set; } = new();
}

public class SaleItemDto
{
    public Guid Id { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? HsnCode { get; set; }
    public string UnitName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal ReturnedAmount { get; set; }
    public decimal RemainingReturnableQuantity { get; set; }
    public decimal NetUnitRefundPrice { get; set; }
    public decimal UnitPrice { get; set; }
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

public class SalePaymentDto
{
    public Guid Id { get; set; }
    public PaymentMethodType PaymentMethod { get; set; }
    public string PaymentMethodName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public class CancelSaleRequest
{
    public string Reason { get; set; } = "Customer requested cancellation";
}

public class CreateSalesReturnRequest
{
    public Guid BranchId { get; set; }
    public Guid OriginalSaleId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public PaymentMethodType RefundPaymentMethod { get; set; } = PaymentMethodType.Cash;
    public SalesReturnSettlementType SettlementType { get; set; } = SalesReturnSettlementType.Refund;
    public string? PaymentReference { get; set; }
    public string? PaymentDetails { get; set; }
    public List<SalesReturnItemRequest> Items { get; set; } = new();

    // Exchange options (when SettlementType == Exchange)
    public DocumentType? ExchangeDocumentType { get; set; }
    public decimal ExchangeBillDiscountPercentage { get; set; } = 0.00m;
    public decimal ExchangeBillDiscountAmount { get; set; } = 0.00m;
    public string? ExchangeNotes { get; set; }
    public List<CheckoutSaleItemRequest>? ExchangeItems { get; set; }
    public List<SalePaymentRequest>? ExchangeBalancePayments { get; set; }
}

public class SalesReturnItemRequest
{
    public Guid ProductVariantId { get; set; }
    public Guid? SaleItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class SalesReturnItemDto
{
    public Guid Id { get; set; }
    public Guid? SaleItemId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? HsnCode { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal RefundAmount { get; set; }
}

public class SalesReturnSummaryDto
{
    public Guid Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public SalesReturnSettlementType SettlementType { get; set; }
    public string SettlementTypeName { get; set; } = string.Empty;
    public decimal RefundAmount { get; set; }
    public decimal ExchangeAmount { get; set; }
    public decimal NetSettlementAmount { get; set; }
    public ReturnSettlementDirection SettlementDirection { get; set; }
    public string SettlementDirectionName { get; set; } = string.Empty;
    public PaymentMethodType RefundPaymentMethod { get; set; }
    public string RefundPaymentMethodName { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
    public string? PaymentDetails { get; set; }
    public Guid? ExchangeSaleId { get; set; }
    public string? ExchangeInvoiceNumber { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<SalesReturnItemDto> Items { get; set; } = new();
}

public class SalesReturnDto : SalesReturnSummaryDto
{
    public Guid? CompanyId { get; set; }
    public string? CompanyLegalName { get; set; }
    public string? CompanyTradeName { get; set; }
    public string? CompanyGstin { get; set; }
    public string? CompanyAddress { get; set; }
    public string? CompanyPhone { get; set; }
    public string? CompanyEmail { get; set; }

    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string? BranchCode { get; set; }
    public string? BranchAddress { get; set; }
    public string? BranchCity { get; set; }
    public string? BranchState { get; set; }
    public string? BranchStateCode { get; set; }
    public string? BranchPhone { get; set; }
    public string? BranchEmail { get; set; }

    public Guid OriginalSaleId { get; set; }
    public string OriginalInvoiceNumber { get; set; } = string.Empty;
    public DateTime OriginalInvoiceDate { get; set; }
    public decimal OriginalInvoiceTotal { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string? CustomerPhone { get; set; }
    public string? CustomerGstin { get; set; }
    public string? CustomerBillingAddress { get; set; }
    public string ProcessedByName { get; set; } = string.Empty;

    public decimal ReturnItemsTaxable { get; set; }
    public decimal ReturnItemsCgst { get; set; }
    public decimal ReturnItemsSgst { get; set; }
    public decimal ReturnItemsIgst { get; set; }
    public decimal ReturnItemsTotalTax { get; set; }

    public SaleDto? OriginalSale { get; set; }
    public SaleDto? ExchangeSale { get; set; }
}

public class CustomerDto
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? TradeName { get; set; }
    public CustomerType CustomerType { get; set; } = CustomerType.UnregisteredRetail;
    public string CustomerTypeName { get; set; } = "Unregistered Retail";
    public string? ContactPerson { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? GSTIN { get; set; }
    public string? RegisteredAddress { get; set; }
    public string? Address { get; set; }
    public string? BillingAddress { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; }
    public string? Pincode { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public int CreditDays { get; set; } = 30;
    public bool IsCreditBlocked { get; set; } = false;
    public CustomerCreditStatus CreditStatus { get; set; } = CustomerCreditStatus.GoodStanding;
    public string CreditStatusName { get; set; } = "Good Standing";
    public bool IsWalkIn { get; set; }
    public bool IsActive { get; set; }

    // GSTIN Verification Metadata (Phase 13)
    public string? GSTINStatus { get; set; }
    public string? TaxpayerType { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public DateTime? CancellationDate { get; set; }
    public DateTime? LastVerifiedAt { get; set; }
    public string? LastVerificationResult { get; set; }
    public string? LastVerificationSource { get; set; }
    public GstinVerificationStatus VerificationStatus { get; set; } = GstinVerificationStatus.NotYetVerified;
    public string VerificationStatusLabel { get; set; } = "Not Yet Verified";
}

public class CreateCustomerRequest
{
    public Guid? CompanyId { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? TradeName { get; set; }
    public CustomerType CustomerType { get; set; } = CustomerType.UnregisteredRetail;
    public string? ContactPerson { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? GSTIN { get; set; }
    public string? RegisteredAddress { get; set; }
    public string? Address { get; set; }
    public string? BillingAddress { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; }
    public string? Pincode { get; set; }
    public decimal CreditLimit { get; set; } = 0.00m;
    public int CreditDays { get; set; } = 30;
    public bool IsCreditBlocked { get; set; } = false;

    // Optional pre-save verification snapshot from GSTIN lookup step
    public Guid? VerificationHistoryId { get; set; }
}

public class UpdateCustomerRequest : CreateCustomerRequest
{
    public bool IsActive { get; set; } = true;
}
