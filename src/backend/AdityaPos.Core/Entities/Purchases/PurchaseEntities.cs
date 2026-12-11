using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Purchases;

public class Supplier : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? GSTIN { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Pincode { get; set; }
    public int CreditPeriodDays { get; set; } = 30;
    public decimal CreditLimit { get; set; } = 0.00m;
    public decimal OutstandingBalance { get; set; } = 0.00m;
    public bool IsActive { get; set; } = true;

    public ICollection<SupplierContact> Contacts { get; set; } = new List<SupplierContact>();
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    public ICollection<PurchaseReceipt> PurchaseReceipts { get; set; } = new List<PurchaseReceipt>();
    public ICollection<SupplierReturn> SupplierReturns { get; set; } = new List<SupplierReturn>();
    public ICollection<SupplierPayment> SupplierPayments { get; set; } = new List<SupplierPayment>();
    public ICollection<SupplierInvoice> SupplierInvoices { get; set; } = new List<SupplierInvoice>();
    public ICollection<SupplierPayableLedger> PayableLedgers { get; set; } = new List<SupplierPayableLedger>();
}

public class SupplierContact : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SupplierId { get; set; }
    public string ContactPerson { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }

    public Supplier? Supplier { get; set; }
}

public class PurchaseOrder : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public decimal SubTotal { get; set; } = 0.00m;
    public decimal TaxAmount { get; set; } = 0.00m;
    public decimal DiscountAmount { get; set; } = 0.00m;
    public decimal TotalAmount { get; set; } = 0.00m;
    public string? Notes { get; set; }

    public Supplier? Supplier { get; set; }
    public Branch? Branch { get; set; }
    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
    public ICollection<PurchaseReceipt> Receipts { get; set; } = new List<PurchaseReceipt>();
}

public class PurchaseOrderItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid ProductVariantId { get; set; }
    public decimal OrderedQuantity { get; set; } = 0.00m;
    public decimal ReceivedQuantity { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
    public Guid? TaxRateId { get; set; }
    public decimal TaxAmount { get; set; } = 0.00m;
    public decimal LineTotal { get; set; } = 0.00m;

    public PurchaseOrder? PurchaseOrder { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    public TaxRate? TaxRate { get; set; }
}

public class PurchaseReceipt : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceiptDate { get; set; } = DateTime.UtcNow;
    public PurchaseReceiptStatus Status { get; set; } = PurchaseReceiptStatus.Received;
    public decimal SubTotal { get; set; } = 0.00m;
    public decimal TaxAmount { get; set; } = 0.00m;
    public decimal TotalAmount { get; set; } = 0.00m;
    public string? Notes { get; set; }

    public Supplier? Supplier { get; set; }
    public Branch? Branch { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public ICollection<PurchaseReceiptItem> Items { get; set; } = new List<PurchaseReceiptItem>();
}

public class PurchaseReceiptItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal ReceivedQuantity { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
    public Guid? TaxRateId { get; set; }
    public decimal TaxAmount { get; set; } = 0.00m;
    public decimal LineTotal { get; set; } = 0.00m;

    public PurchaseReceipt? PurchaseReceipt { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    public TaxRate? TaxRate { get; set; }
}

public class SupplierReturn : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public string Reason { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; } = 0.00m;
    public SupplierReturnStatus Status { get; set; } = SupplierReturnStatus.Dispatched;

    public Supplier? Supplier { get; set; }
    public Branch? Branch { get; set; }
    public SupplierInvoice? SupplierInvoice { get; set; }
    public ICollection<SupplierReturnItem> Items { get; set; } = new List<SupplierReturnItem>();
}

public class SupplierReturnItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SupplierReturnId { get; set; }
    public Guid ProductVariantId { get; set; }
    public decimal ReturnQuantity { get; set; } = 0.00m;
    public decimal UnitCost { get; set; } = 0.00m;
    public decimal LineTotal { get; set; } = 0.00m;

    public SupplierReturn? SupplierReturn { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}

public class SupplierInvoice : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? PurchaseReceiptId { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public string InternalInvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; } = DateTime.UtcNow;
    public decimal SubTotal { get; set; } = 0.00m;
    public decimal DiscountAmount { get; set; } = 0.00m;
    public decimal TaxableAmount { get; set; } = 0.00m;
    public decimal TaxAmount { get; set; } = 0.00m;
    public decimal OtherCharges { get; set; } = 0.00m;
    public decimal GrandTotal { get; set; } = 0.00m;
    public decimal PaidAmount { get; set; } = 0.00m;
    public decimal BalanceDue { get; set; } = 0.00m;
    public SupplierInvoiceStatus Status { get; set; } = SupplierInvoiceStatus.Posted;
    public string? Notes { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Supplier? Supplier { get; set; }
    public PurchaseReceipt? PurchaseReceipt { get; set; }
    public ICollection<SupplierPaymentAllocation> PaymentAllocations { get; set; } = new List<SupplierPaymentAllocation>();
    public ICollection<SupplierPayableLedger> LedgerEntries { get; set; } = new List<SupplierPayableLedger>();
}

public class SupplierPayment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; } = 0.00m;
    public decimal AllocatedAmount { get; set; } = 0.00m;
    public decimal UnallocatedAmount { get; set; } = 0.00m;
    public SupplierPaymentMethod PaymentMethod { get; set; } = SupplierPaymentMethod.BankTransfer;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public SupplierPaymentStatus Status { get; set; } = SupplierPaymentStatus.Active;
    public DateTime? ReversedAt { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public string? ReversalReason { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Supplier? Supplier { get; set; }
    public ICollection<SupplierPaymentAllocation> Allocations { get; set; } = new List<SupplierPaymentAllocation>();
    public ICollection<SupplierPayableLedger> LedgerEntries { get; set; } = new List<SupplierPayableLedger>();
}

public class SupplierPaymentAllocation : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid SupplierPaymentId { get; set; }
    public Guid SupplierInvoiceId { get; set; }
    public decimal AllocatedAmount { get; set; } = 0.00m;
    public DateTime AllocationDate { get; set; } = DateTime.UtcNow;
    public bool IsReversed { get; set; } = false;
    public DateTime? ReversedAt { get; set; }

    public Tenant? Tenant { get; set; }
    public SupplierPayment? SupplierPayment { get; set; }
    public SupplierInvoice? SupplierInvoice { get; set; }
}

public class SupplierPayableLedger : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? SupplierPaymentId { get; set; }
    public Guid? SupplierReturnId { get; set; }
    public PayableEntryType EntryType { get; set; }
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; } = 0.00m;
    public decimal CreditAmount { get; set; } = 0.00m;
    public decimal RunningBalance { get; set; } = 0.00m;
    public string Description { get; set; } = string.Empty;
    public Guid? CreatedByUserId { get; set; }

    public Tenant? Tenant { get; set; }
    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Supplier? Supplier { get; set; }
    public SupplierInvoice? SupplierInvoice { get; set; }
    public SupplierPayment? SupplierPayment { get; set; }
    public SupplierReturn? SupplierReturn { get; set; }
}
