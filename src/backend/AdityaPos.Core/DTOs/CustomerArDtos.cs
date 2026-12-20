using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class CustomerPaymentDto
{
    public Guid Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal UnallocatedAmount { get; set; }
    public PaymentMethodType PaymentMethod { get; set; }
    public string PaymentMethodName { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public CustomerPaymentStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public Guid? ReceivedByUserId { get; set; }
    public string? ReceivedByUserName { get; set; }
    public DateTime? ReversedAt { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public string? ReversedByUserName { get; set; }
    public string? ReversalReason { get; set; }
    public List<PaymentAllocationDto> Allocations { get; set; } = new();
}

public class PaymentAllocationDto
{
    public Guid Id { get; set; }
    public Guid CustomerPaymentId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public Guid SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public decimal InvoiceTotal { get; set; }
    public decimal AllocatedAmount { get; set; }
    public DateTime AllocationDate { get; set; }
    public bool IsReversed { get; set; }
    public DateTime? ReversedAt { get; set; }
}

public class RecordCustomerPaymentRequest
{
    public Guid CustomerId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public DateTime? PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Cash;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public List<PaymentInvoiceAllocationRequest>? Allocations { get; set; }
}

public class PaymentInvoiceAllocationRequest
{
    public Guid SaleId { get; set; }
    public decimal AllocatedAmount { get; set; }
}

public class ReverseCustomerPaymentRequest
{
    public string Reason { get; set; } = "Customer payment cancelled/reversed";
}

public class CustomerReceivableLedgerEntryDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? CustomerPaymentId { get; set; }
    public Guid? SalesReturnId { get; set; }
    public ReceivableEntryType EntryType { get; set; }
    public string EntryTypeName { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string? PaymentMethodName { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByUserName { get; set; }
}

public class CustomerOutstandingInvoiceDto
{
    public Guid SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime? DueDate { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public decimal GrandTotal { get; set; }
    public decimal PaidAtSale { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal RemainingBalanceDue { get; set; }
    public int DaysOverdue { get; set; }
    public bool IsOverdue { get; set; }
}

public class CustomerReceivableSummaryDto
{
    public Guid CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public int CreditDays { get; set; }
    public bool IsCreditBlocked { get; set; }
    public CustomerCreditStatus CreditStatus { get; set; }
    public string CreditStatusName { get; set; } = string.Empty;
    public decimal TotalOutstandingBalance { get; set; }
    public decimal TotalOverdueBalance { get; set; }
    public decimal UnallocatedAdvanceBalance { get; set; }
    public decimal NetReceivableBalance { get; set; }
    public List<CustomerCompanyBalanceDto> CompanyBalances { get; set; } = new();
    public List<CustomerBranchBalanceDto> BranchBalances { get; set; } = new();
}

public class CustomerBranchBalanceDto
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal OverdueBalance { get; set; }
    public decimal UnallocatedAdvance { get; set; }
}

public class CustomerCompanyBalanceDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal OverdueBalance { get; set; }
    public decimal UnallocatedAdvance { get; set; }
}

public class AccountsReceivableDashboardDto
{
    public decimal TotalReceivables { get; set; }
    public decimal TotalOverdue { get; set; }
    public decimal TotalUnallocatedAdvances { get; set; }
    public int TotalCreditCustomers { get; set; }
    public int OverLimitCustomersCount { get; set; }
    public int OverdueCustomersCount { get; set; }
    public List<CompanyArSummaryDto> CompanySummaries { get; set; } = new();
    public List<CustomerReceivableSummaryDto> TopDebtors { get; set; } = new();
    public List<CustomerPaymentDto> RecentPayments { get; set; } = new();
}

public class CompanyArSummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public decimal TotalReceivable { get; set; }
    public decimal TotalOverdue { get; set; }
    public decimal CurrentMonthCollected { get; set; }
    public decimal UnallocatedAdvances { get; set; }
}

public class ReceivablesAgingReportDto
{
    public DateTime AsOfDate { get; set; }
    public decimal TotalReceivable { get; set; }
    public decimal CurrentBucket { get; set; } // 0-30 days
    public decimal Bucket31To60 { get; set; } // 31-60 days
    public decimal Bucket61To90 { get; set; } // 61-90 days
    public decimal BucketOver90 { get; set; } // 90+ days
    public List<CustomerAgingRowDto> CustomerRows { get; set; } = new();
}

public class CustomerAgingRowDto
{
    public Guid CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public decimal TotalOutstanding { get; set; }
    public decimal CurrentBucket { get; set; }
    public decimal Bucket31To60 { get; set; }
    public decimal Bucket61To90 { get; set; }
    public decimal BucketOver90 { get; set; }
    public DateTime? OldestInvoiceDate { get; set; }
    public decimal CreditLimit { get; set; }
    public int CreditDays { get; set; }
}

public class CustomerStatementDto
{
    public Guid CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerAddress { get; set; }
    public string? CustomerGstin { get; set; }
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyGstin { get; set; }
    public string? CompanyAddress { get; set; }
    public string? CompanyPhone { get; set; }
    public string? CompanyEmail { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchAddress { get; set; }
    public string? BranchPhone { get; set; }
    public bool IsLifetime { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal ClosingBalance { get; set; }
    public List<CustomerStatementLineDto> Entries { get; set; } = new();
    public List<CustomerOutstandingInvoiceDto> OutstandingInvoices { get; set; } = new();
}

public class CustomerStatementLineDto
{
    public DateTime Date { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public string? PaymentMethodName { get; set; }
    public string? BranchName { get; set; }
    public string? CompanyName { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal RunningBalance { get; set; }
}

public class UpdateCustomerCreditConfigRequest
{
    public decimal CreditLimit { get; set; }
    public int CreditDays { get; set; } = 30;
    public bool IsCreditBlocked { get; set; } = false;
}
