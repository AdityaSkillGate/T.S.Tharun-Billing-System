using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class SupplierInvoiceDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public Guid? PurchaseReceiptId { get; set; }
    public string? PurchaseReceiptNumber { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public string InternalInvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal OtherCharges { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceDue { get; set; }
    public SupplierInvoiceStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int OverdueDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SupplierPaymentAllocationDto> Allocations { get; set; } = new();
}

public class CreateSupplierInvoiceRequest
{
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid? PurchaseReceiptId { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public int? CreditPeriodDays { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal OtherCharges { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Notes { get; set; }
}

public class RecordSupplierPaymentVoucherRequest
{
    public Guid SupplierId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTime? PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public SupplierPaymentMethod PaymentMethod { get; set; } = SupplierPaymentMethod.BankTransfer;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public bool AutoAllocateFIFO { get; set; } = true;
    public List<SupplierInvoiceAllocationRequest>? Allocations { get; set; }
}

public class SupplierInvoiceAllocationRequest
{
    public Guid SupplierInvoiceId { get; set; }
    public decimal Amount { get; set; }
}

public class SupplierPaymentAllocationDto
{
    public Guid Id { get; set; }
    public Guid SupplierPaymentId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public Guid SupplierInvoiceId { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public string InternalInvoiceNumber { get; set; } = string.Empty;
    public decimal AllocatedAmount { get; set; }
    public DateTime AllocationDate { get; set; }
    public bool IsReversed { get; set; }
    public DateTime? ReversedAt { get; set; }
}

public class ReverseSupplierPaymentRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class AllocateSupplierAdvanceRequest
{
    public Guid SupplierPaymentId { get; set; }
    public Guid SupplierInvoiceId { get; set; }
    public decimal Amount { get; set; }
}

public class SupplierPayableLedgerDto
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? SupplierPaymentId { get; set; }
    public Guid? SupplierReturnId { get; set; }
    public PayableEntryType EntryType { get; set; }
    public string EntryTypeName { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SupplierPayableSummaryDto
{
    public Guid SupplierId { get; set; }
    public string SupplierCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string? GSTIN { get; set; }
    public string Phone { get; set; } = string.Empty;
    public int CreditPeriodDays { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal TotalPayable { get; set; }
    public decimal TotalOverdue { get; set; }
    public decimal TotalAdvance { get; set; }
    public SupplierPayableStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public List<CompanyPayableSummaryDto> CompanyBalances { get; set; } = new();
}

public class CompanyPayableSummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public decimal TotalPayable { get; set; }
    public decimal TotalOverdue { get; set; }
    public decimal TotalAdvance { get; set; }
    public int OpenInvoiceCount { get; set; }
    public int OverdueInvoiceCount { get; set; }
}

public class SupplierStatementRequest
{
    public Guid SupplierId { get; set; }
    public Guid CompanyId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class SupplierStatementDto
{
    public string SellerCompanyName { get; set; } = string.Empty;
    public string SellerGSTIN { get; set; } = string.Empty;
    public string SellerAddress { get; set; } = string.Empty;
    public string SellerPhone { get; set; } = string.Empty;
    public string SellerEmail { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string SupplierCode { get; set; } = string.Empty;
    public string? SupplierGSTIN { get; set; }
    public string SupplierPhone { get; set; } = string.Empty;
    public string? SupplierAddress { get; set; }

    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public decimal OpeningBalance { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal ClosingBalance { get; set; }

    public List<SupplierStatementLineDto> Lines { get; set; } = new();
}

public class SupplierStatementLineDto
{
    public DateTime Date { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string EntryType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
}

public class SupplierAgingReportDto
{
    public DateTime AsOfDate { get; set; }
    public decimal TotalPayable { get; set; }
    public decimal CurrentNotDue { get; set; }
    public decimal Days1To30 { get; set; }
    public decimal Days31To60 { get; set; }
    public decimal Days61To90 { get; set; }
    public decimal Days90Plus { get; set; }
    public List<SupplierAgingItemDto> SupplierBreakdown { get; set; } = new();
}

public class SupplierAgingItemDto
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public decimal TotalPayable { get; set; }
    public decimal CurrentNotDue { get; set; }
    public decimal Days1To30 { get; set; }
    public decimal Days31To60 { get; set; }
    public decimal Days61To90 { get; set; }
    public decimal Days90Plus { get; set; }
    public decimal TotalAdvance { get; set; }
}

public class SupplierApDashboardDto
{
    public decimal TotalPayable { get; set; }
    public decimal TotalOverdue { get; set; }
    public decimal TotalAdvances { get; set; }
    public decimal PaymentsThisMonth { get; set; }
    public int TotalSuppliersWithDues { get; set; }
    public int OverdueSupplierCount { get; set; }
    public CompanyPayableSummaryDto? TharunPaintsSummary { get; set; }
    public CompanyPayableSummaryDto? UniTechSummary { get; set; }
}
