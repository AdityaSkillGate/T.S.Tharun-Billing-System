namespace AdityaPos.Core.Enums;

public enum BusinessProfileType
{
    PaintRetail = 1,
    ElectricalRetail = 2,
    PlumbingRetail = 3,
    HardwareRetail = 4,
    Supermarket = 5,
    ElectronicsRetail = 6,
    GeneralRetail = 7,
    CustomRetail = 8
}

public enum CounterType
{
    RetailPOS = 1,
    WholesaleCounter = 2,
    ExpressCheckout = 3,
    ReturnCounter = 4
}

public enum StockTransactionType
{
    OpeningStock = 1,
    PurchaseReceipt = 2,
    SaleGst = 3,
    SaleNonGst = 4,
    CustomerReturn = 5,
    SupplierReturn = 6,
    BranchTransferOut = 7,
    BranchTransferIn = 8,
    StockAdjustmentPlus = 9,
    StockAdjustmentMinus = 10,
    DamagedStock = 11,
    ExpiredStock = 12,
    TransferDispatchReversal = 13,
    TransferReceiptReversal = 14,
    TransferDiscrepancy = 15
}

public enum DocumentType
{
    GstTaxInvoice = 1,
    NonGstRetailBill = 2,
    SalesReturnNote = 3,
    PurchaseInvoice = 4,
    StockTransferNote = 5,
    EstimateQuotation = 6
}

public enum PurchaseOrderStatus
{
    Draft = 1,
    Approved = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

public enum PurchaseReceiptStatus
{
    Draft = 1,
    Received = 2,
    Cancelled = 3
}

public enum SupplierReturnStatus
{
    Draft = 1,
    Approved = 2,
    Dispatched = 3,
    Cancelled = 4
}

public enum StockTransferStatus
{
    Draft = 1,
    Requested = 2,
    PendingApproval = 2,
    Approved = 3,
    Dispatched = 4,
    PartiallyReceived = 5,
    Received = 6,
    Rejected = 7,
    Cancelled = 8,
    ClosedWithDiscrepancy = 9
}

public enum TransferType
{
    SameCompany = 1,
    InterCompany = 2
}

public enum DiscrepancyReason
{
    None = 0,
    DamagedInTransit = 1,
    MissingInTransit = 2,
    QuantityMismatch = 3,
    Other = 4
}

public enum DiscrepancyStatus
{
    None = 0,
    PendingReview = 1,
    Resolved = 2,
    WrittenOff = 3
}

public enum DiscrepancyResolutionAction
{
    WriteOffAsLoss = 1,
    AcceptDiscrepancy = 2,
    RecoverGoods = 3
}

public enum StockAdjustmentReason
{
    StockCountCorrection = 1,
    Damaged = 2,
    Expired = 3,
    InternalUse = 4,
    ReturnToStock = 5,
    Other = 6,
    NewStock = 7
}

public enum StockAdjustmentType
{
    Increase = 1,
    Decrease = 2
}

public enum StockCountStatus
{
    Draft = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum SupplierPaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    Cheque = 3,
    UPI = 4,
    Other = 5
}

public enum StockAlertType
{
    LowStock = 1,
    OutOfStock = 2,
    ReorderLevelReached = 3,
    ExpiringSoon = 4
}


public enum SaleStatus
{
    Completed = 1,
    Held = 2,
    Cancelled = 3,
    PartiallyRefunded = 4,
    Refunded = 5
}

public enum PaymentMethodType
{
    Cash = 1,
    UPI = 2,
    Card = 3,
    Credit = 4,
    Split = 5,
    Other = 6
}

public enum TaxCalculationType
{
    Exclusive = 1,
    Inclusive = 2
}

public enum ReceivableEntryType
{
    InvoiceDebit = 1,
    PaymentCredit = 2,
    ReturnCredit = 3,
    AdjustmentDebit = 4,
    AdjustmentCredit = 5,
    PaymentReversalDebit = 6
}

public enum CustomerPaymentStatus
{
    Active = 1,
    Reversed = 2
}

public enum CustomerCreditStatus
{
    GoodStanding = 1,
    NearLimit = 2,
    OverLimit = 3,
    Blocked = 4
}

public enum PayableEntryType
{
    InvoiceCredit = 1,
    PaymentDebit = 2,
    ReturnDebit = 3,
    AdjustmentDebit = 4,
    AdjustmentCredit = 5,
    PaymentReversalCredit = 6
}

public enum SupplierInvoiceStatus
{
    Draft = 1,
    Posted = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Cancelled = 5
}

public enum SupplierPaymentStatus
{
    Active = 1,
    Reversed = 2
}

public enum SupplierPayableStatus
{
    GoodStanding = 1,
    NearCreditLimit = 2,
    OverCreditLimit = 3,
    PaymentOverdue = 4
}

public enum ReconciliationRunStatus
{
    Pending = 1,
    Running = 2,
    Completed = 3,
    Failed = 4
}

public enum ReconciliationScope
{
    All = 1,
    CustomerAr = 2,
    SupplierAp = 3,
    Inventory = 4,
    StockTransfers = 5,
    PaymentsAndAdvances = 6,
    GeneralLedger = 7,
    BankReconciliation = 8,
    ExpensesAndClosing = 9,
    GstTaxCompliance = 10
}

public enum ReconciliationCategory
{
    CustomerAr = 1,
    SupplierAp = 2,
    CustomerPayment = 3,
    SupplierPayment = 4,
    CustomerAdvance = 5,
    SupplierAdvance = 6,
    BranchStock = 7,
    PurchaseReceipt = 8,
    SalesStock = 9,
    StockTransfer = 10,
    GeneralLedgerBalance = 11,
    ArControlReconciliation = 12,
    ApControlReconciliation = 13,
    CashBankReconciliation = 14,
    ExpenseReconciliation = 15,
    PettyCashReconciliation = 16,
    DailyClosingReconciliation = 17,
    GstSalesTax = 18,
    GstPurchaseTax = 19,
    GstComplianceValidation = 20
}

public enum ReconciliationSeverity
{
    Info = 1,
    Warning = 2,
    Error = 3
}

public enum ReconciliationStatus
{
    Passed = 1,
    DiscrepancyDetected = 2,
    Resolved = 3
}

// ==========================================
// PHASE 7: GENERAL LEDGER ENUMS
// ==========================================

public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Income = 4,
    Expense = 5
}

public enum AccountNature
{
    Debit = 1,
    Credit = 2
}

public enum JournalStatus
{
    Draft = 1,
    Posted = 2,
    Reversed = 3
}

public enum JournalSourceModule
{
    General = 1,
    Sales = 2,
    Purchases = 3,
    CustomerAR = 4,
    SupplierAP = 5,
    Inventory = 6,
    OpeningBalance = 7,
    CashBank = 8,
    Expenses = 9
}

public enum SystemAccountRole
{
    None = 0,
    CashInHand = 1,
    Bank = 2,
    AccountsReceivable = 3,
    CustomerAdvance = 4,
    AccountsPayable = 5,
    SupplierAdvance = 6,
    Inventory = 7,
    SalesRevenue = 8,
    SalesReturns = 9,
    Purchases = 10,
    PurchaseReturns = 11,
    InputCgst = 12,
    InputSgst = 13,
    InputIgst = 14,
    OutputCgst = 15,
    OutputSgst = 16,
    OutputIgst = 17,
    RoundOff = 18,
    Capital = 19,
    Drawings = 20,
    OpeningBalanceEquity = 21
}

// ==========================================
// PHASE 8: CASH, BANK & BANK RECONCILIATION
// ==========================================

public enum CashBankAccountType
{
    Cash = 1,
    Bank = 2,
    UPI = 3,
    PettyCash = 4
}

public enum CashBankTransactionType
{
    Receipt = 1,
    Payment = 2,
    InternalTransfer = 3,
    Deposit = 4,
    Withdrawal = 5,
    BankCharge = 6,
    Interest = 7,
    Adjustment = 8,
    Reversal = 9
}

public enum InternalTransferStatus
{
    Completed = 1,
    Cancelled = 2
}

public enum BankReconciliationStatus
{
    Draft = 1,
    Reconciled = 2
}

public enum BankStatementMatchStatus
{
    Unmatched = 1,
    Matched = 2,
    Excluded = 3
}

// ==========================================
// PHASE 9: EXPENSES, PETTY CASH & DAILY CLOSING
// ==========================================

public enum ExpenseStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Posted = 4,
    Rejected = 5,
    Reversed = 6
}

public enum ExpensePaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    UPI = 3,
    Cheque = 4,
    PettyCash = 5
}

public enum PettyCashTransactionType
{
    OpeningFloat = 1,
    Replenishment = 2,
    ExpenseDisbursement = 3,
    CashDrop = 4,
    DiscrepancyAdjustment = 5
}

public enum DailyClosingStatus
{
    Open = 1,
    Closed = 2,
    Reopened = 3
}

public enum CashDrawerActionType
{
    Opening = 1,
    CashSale = 2,
    CashRefund = 3,
    CashCustomerReceipt = 4,
    CashSupplierPayment = 5,
    CashExpense = 6,
    CashAddition = 7,
    CashRemoval = 8,
    Closing = 9
}

public enum GstSupplyType
{
    B2B = 1,                         // Registered Customer (with GSTIN)
    B2CL = 2,                        // Interstate Unregistered Customer (> Rs 2,50,000)
    B2CS = 3,                        // Intrastate / Small Interstate Unregistered Customer (<= Rs 2,50,000)
    CreditDebitNoteRegistered = 4,   // CDNR
    CreditDebitNoteUnregistered = 5, // CDNUR
    NilRatedExempt = 6               // Nil-rated, exempted or non-GST outward supplies
}

public enum GstValidationSeverity
{
    Error = 1,   // Blocks compliance / tax calculation discrepancy / invalid GSTIN
    Warning = 2  // Missing optional details / HSN fallback
}

public enum GstValidationErrorCode
{
    MissingCustomerGstinOnB2B = 1,
    InvalidGstinFormat = 2,
    MissingHsnSacCode = 3,
    MissingPlaceOfSupply = 4,
    TaxCalculationMismatch = 5,
    DuplicateInvoiceNumber = 6,
    MissingTaxBreakdown = 7,
    MissingCreditNoteOriginalInvoice = 8,
    CrossCompanyGstinMismatch = 9,
    TaxTypeMismatch = 10 // e.g. IGST on intra-state or CGST/SGST on inter-state
}

public enum ItcEligibility
{
    Inputs = 1,
    InputServices = 2,
    CapitalGoods = 3,
    IneligibleBlocked = 4
}

// ==========================================
// PHASE 13: CUSTOMER GSTIN VERIFICATION ENUMS
// ==========================================

public enum CustomerType
{
    UnregisteredRetail = 1,
    RegisteredB2B = 2,
    CompositionDealer = 3,
    ContractorBuilder = 4,
    GovernmentInstitutional = 5
}

public enum GstinVerificationStatus
{
    NotYetVerified = 0,
    VerifiedActive = 1,
    VerifiedSuspended = 2,
    VerifiedCancelled = 3,
    VerifiedInactive = 4,
    NotFound = 5,
    VerificationFailed = 6
}

// ==========================================
// PHASE 14: ESTIMATE / QUOTATION ENUMS
// ==========================================

public enum EstimateStatus
{
    Draft = 1,
    Sent = 2,
    Accepted = 3,
    Rejected = 4,
    Expired = 5,
    Converted = 6
}

// ==========================================
// PHASE 15: SALES RETURN & EXCHANGE ENUMS
// ==========================================

public enum SalesReturnSettlementType
{
    Refund = 1,
    Exchange = 2
}

public enum ReturnSettlementDirection
{
    RefundToCustomer = 1,
    CollectFromCustomer = 2,
    EvenExchange = 3,
    CustomerCreditAdjustment = 4
}

