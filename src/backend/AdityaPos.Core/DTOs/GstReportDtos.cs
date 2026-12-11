using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

// ==========================================
// SALES GST REGISTER DTOs (GSTR-1 WORKUP)
// ==========================================

public class GstSalesRegisterFilterRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public GstSupplyType? SupplyType { get; set; }
    public string? HsnCode { get; set; }
}

public class GstSalesRegisterRowDto
{
    public Guid SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerGstin { get; set; }
    public string CustomerStateCode { get; set; } = "33";
    public string PlaceOfSupply { get; set; } = "33 - Tamil Nadu";
    public string DocumentType { get; set; } = "Tax Invoice";
    public GstSupplyType SupplyType { get; set; }
    public string SupplyTypeName => SupplyType.ToString();
    public string? HsnCode { get; set; }
    public decimal Quantity { get; set; } = 1.00m;
    public decimal TaxRatePercentage { get; set; }
    public decimal TaxableValue { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal CessAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal InvoiceTotalValue { get; set; }
    public string? CreditNoteReference { get; set; }
    public string BranchCode { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public bool IsReverseCharge { get; set; } = false;
}

public class GstSalesRegisterResponseDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public string StateCode { get; set; } = "33";
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public decimal TotalTaxableValue { get; set; }
    public decimal TotalCgst { get; set; }
    public decimal TotalSgst { get; set; }
    public decimal TotalIgst { get; set; }
    public decimal TotalCess { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalInvoiceValue { get; set; }
    public int TotalInvoicesCount { get; set; }

    public int B2BCount { get; set; }
    public int B2CLCount { get; set; }
    public int B2CSCount { get; set; }
    public int CreditNotesCount { get; set; }

    public List<GstSalesRegisterRowDto> Rows { get; set; } = new();
}

// ==========================================
// PURCHASE GST REGISTER DTOs (GSTR-2B WORKUP)
// ==========================================

public class GstPurchaseRegisterFilterRequest
{
    [Required]
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid? SupplierId { get; set; }
    public ItcEligibility? ItcEligibility { get; set; }
}

public class GstPurchaseRegisterRowDto
{
    public Guid SourceDocumentId { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public string InternalInvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? SupplierGstin { get; set; }
    public string SupplierStateCode { get; set; } = "33";
    public string PlaceOfSupply { get; set; } = "33 - Tamil Nadu";
    public string DocumentType { get; set; } = "Purchase Invoice"; // Purchase Invoice, Expense Voucher, Debit Note
    public string? HsnCode { get; set; }
    public decimal Quantity { get; set; } = 1.00m;
    public decimal TaxRatePercentage { get; set; }
    public decimal TaxableValue { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal InvoiceTotalValue { get; set; }
    public string? ReturnOrCreditNoteReference { get; set; }
    public ItcEligibility ItcEligibility { get; set; } = ItcEligibility.Inputs;
    public string ItcEligibilityName => ItcEligibility.ToString();
    public string BranchCode { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
}

public class GstPurchaseRegisterResponseDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public string StateCode { get; set; } = "33";
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public decimal TotalTaxableValue { get; set; }
    public decimal TotalCgst { get; set; }
    public decimal TotalSgst { get; set; }
    public decimal TotalIgst { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalInvoiceValue { get; set; }
    public int TotalInvoicesCount { get; set; }

    public decimal EligibleItcTotal { get; set; }
    public decimal IneligibleItcTotal { get; set; }

    public List<GstPurchaseRegisterRowDto> Rows { get; set; } = new();
}

// ==========================================
// COMPREHENSIVE GST SUMMARY DTOs (GSTR-3B PREPARATION)
// ==========================================

public class GstComprehensiveSummaryDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public string StateCode { get; set; } = "33";
    public string PeriodDescription { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    // 1. Outward Taxable Supplies (Sales & Output Tax)
    public decimal GrossSalesTaxable { get; set; }
    public decimal GrossOutputCgst { get; set; }
    public decimal GrossOutputSgst { get; set; }
    public decimal GrossOutputIgst { get; set; }
    public decimal GrossOutputCess { get; set; }
    public decimal GrossOutputTotalTax { get; set; }

    // Outward Returns / Credit Notes
    public decimal SalesReturnsTaxable { get; set; }
    public decimal SalesReturnsCgst { get; set; }
    public decimal SalesReturnsSgst { get; set; }
    public decimal SalesReturnsIgst { get; set; }

    // Net Outward Supplies
    public decimal NetOutwardTaxable { get; set; }
    public decimal NetOutputCgst { get; set; }
    public decimal NetOutputSgst { get; set; }
    public decimal NetOutputIgst { get; set; }
    public decimal NetTotalOutputTax { get; set; }

    // 2. Inward Supplies & Input Tax Credit (ITC)
    // Purchases
    public decimal GrossPurchasesTaxable { get; set; }
    public decimal PurchasesInputCgst { get; set; }
    public decimal PurchasesInputSgst { get; set; }
    public decimal PurchasesInputIgst { get; set; }

    // Claimable Operating Expenses
    public decimal OperatingExpensesTaxable { get; set; }
    public decimal ExpensesInputCgst { get; set; }
    public decimal ExpensesInputSgst { get; set; }
    public decimal ExpensesInputIgst { get; set; }

    // Purchase Returns / Supplier Debit Notes
    public decimal PurchaseReturnsTaxable { get; set; }
    public decimal PurchaseReturnsCgst { get; set; }
    public decimal PurchaseReturnsSgst { get; set; }
    public decimal PurchaseReturnsIgst { get; set; }

    // Total Available ITC
    public decimal TotalInputCgstAvailable { get; set; }
    public decimal TotalInputSgstAvailable { get; set; }
    public decimal TotalInputIgstAvailable { get; set; }
    public decimal TotalItcAvailable { get; set; }
    public decimal IneligibleOrBlockedItc { get; set; }

    // 3. Tax Liability Workup
    public decimal IndicativePayableCgst { get; set; }
    public decimal IndicativePayableSgst { get; set; }
    public decimal IndicativePayableIgst { get; set; }
    public decimal IndicativeNetPayableTax { get; set; }

    public int TotalSalesCount { get; set; }
    public int TotalPurchasesCount { get; set; }
    public int TotalExpensesCount { get; set; }
    public int TotalReturnsCount { get; set; }

    public List<HsnTaxSummaryDto> HsnSummaries { get; set; } = new();

    // Mandatory Compliance Disclaimer
    public string StatutoryDisclaimer { get; set; } =
        "This report is a preparation worksheet for GST return filing (GSTR-1, GSTR-2B, and GSTR-3B) derived from ERP transaction records. Input Tax Credit (ITC) eligibility, reverse charge liabilities, and final set-off must be independently audited and reviewed by a qualified Chartered Accountant / GST Tax Professional before submitting returns on the GSTN portal. Do not rely on unreviewed automated calculations for statutory tax liability.";
}

// ==========================================
// VALIDATION & EXCEPTION REPORT DTOs
// ==========================================

public class GstValidationFindingDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DocumentType { get; set; } = string.Empty; // Sale, SupplierInvoice, SalesReturn, ExpenseVoucher
    public Guid DocumentId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public DateTime DocumentDate { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public GstValidationSeverity Severity { get; set; }
    public string SeverityName => Severity.ToString();
    public GstValidationErrorCode ErrorCode { get; set; }
    public string ErrorCodeName => ErrorCode.ToString();
    public string ErrorTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AffectedField { get; set; } = string.Empty;
    public string? ExpectedValue { get; set; }
    public string? ActualValue { get; set; }
}

public class GstValidationExceptionReportDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string GSTIN { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public int TotalFindingsCount { get; set; }
    public int ErrorCount { get; set; }
    public int WarningCount { get; set; }

    public List<GstValidationFindingDto> Findings { get; set; } = new();
}
