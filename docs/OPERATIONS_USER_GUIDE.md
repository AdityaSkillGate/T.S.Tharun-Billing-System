# Comprehensive Operations & User Guide

**Project:** Centralized Multi-Company Billing & Business Management ERP  
**Applicable For:** T.S. Tharun Paints & UniTech Construction Chemicals  
**Target Audience:** Business Proprietor, Branch Managers, Cashiers, and Accountants  

---

## 1. POS Billing & Retail Sales Workflow

### 1.1 Starting the Day
1. Cashier logs into POS terminal with assigned credentials.
2. The system checks if the counter has an active session. If not, the cashier enters the **Opening Cash Float** (e.g. ₹2,000 in notes and coins).
3. The counter status changes to `Active`.

### 1.2 Checkout Process
1. Scan product barcode using a standard barcode scanner or search by product name/SKU.
2. Adjust quantity and apply line discounts if permitted.
3. Select payment method:
   - **Cash:** Enter tender amount; the system calculates exact change.
   - **UPI / Card:** Enter reference/UTR number.
   - **Split Payment:** Enter multiple payments across Cash, Card, and UPI.
4. Click **Complete Checkout** (`F12` or click button).
5. Thermal receipt (80mm/58mm) or standard tax invoice is automatically generated and printed.
6. The product inventory is decremented instantly in `BranchStock`.

---

## 2. B2B Sales & Customer Credit (AR)

### 2.1 Generating a GST Tax Invoice
1. Select **B2B / Credit Sale** in the billing console.
2. Select or add a registered customer with a valid 15-digit GSTIN.
3. The system automatically inspects the customer's state code against the billing branch's state code:
   - **Intra-State (`33 - Tamil Nadu`):** CGST (9%) + SGST (9%) applied.
   - **Inter-State (Outside TN):** IGST (18%) applied.
4. Select **Credit** as the primary payment method.

### 2.2 Credit Limit Checks & Manager Override
- If the new invoice causes the customer's outstanding balance to exceed their assigned `CreditLimit`, checkout is blocked with an alert.
- A branch manager or proprietor can authorize checkout by providing an override reason.
- The invoice balance is automatically posted to the customer's Accounts Receivable ledger.

### 2.3 Customer Payments & Allocations
1. Go to **Customer Credit & AR -> Record Payment**.
2. Select Customer, Company, Branch, Payment Date, Payment Method, and Amount.
3. Select invoices to allocate the payment against (FIFO auto-allocation or manual invoice selection).
4. If payment exceeds outstanding invoices, the excess amount is recorded as a **Customer Advance**, which can be applied to future invoices.

---

## 3. Supplier Purchases & Accounts Payable (AP)

### 3.1 Goods Receipt (Inward Stock)
1. Navigate to **Purchases -> Inward Goods Receipt**.
2. Select Supplier, Destination Branch, and enter PO/Challan reference.
3. Enter received quantities. Upon confirmation, branch stock is incremented, and purchase stock transaction is logged.

### 3.2 Supplier Invoice Entry
1. Navigate to **Accounts Payable -> Supplier Invoices**.
2. Enter Supplier Invoice Number, Invoice Date, Line items with HSN and GST rate.
3. Confirm invoice to create AP liability in the General Ledger.

### 3.3 Supplier Payment Disbursement
1. Go to **Accounts Payable -> Record Payment**.
2. Enter disbursement amount, select company bank/cash account, and allocate to unpaid supplier bills.

---

## 4. Inter-Branch Stock Transfers

### 4.1 Intra-Company Stock Transfer (Same Legal Entity)
- **Example:** `TSTP-SKL` to `TSTP-VLG` (both owned by T.S. Tharun Paints).
- **Document Issued:** **Delivery Challan**.
- **Tax Liability:** ₹0 (No GST invoice generated).
- **Workflow:**
  1. Source branch initiates transfer request and dispatches goods (`InTransit` status).
  2. Source inventory is reduced.
  3. Destination branch inspects shipment and confirms receipt.
  4. If all units are received, status updates to `Completed`.
  5. If units are damaged or missing, destination records a **Partial Receipt** with discrepancy reasons.

### 4.2 Inter-Company Stock Transfer (Different Legal Entities)
- **Example:** `TSTP-SKL` (Paints) to `UT-SKL` (Chemicals).
- **Document Issued:** **GST Tax Invoice**.
- **Tax Liability:** Full GST (IGST/CGST/SGST) is calculated and posted to the General Ledger as Outward Tax Liability for the sender and Eligible Input Tax Credit (ITC) for the recipient.

---

## 5. Expenses, Petty Cash & Daily Branch Closing

### 5.1 Operating Expense Vouchers
1. Navigate to **Expenses -> New Expense Voucher**.
2. Select Company, Branch, Expense Category (Rent, Electricity, Fuel, Staff Welfare, Repairs), Payee, and Amount.
3. Select Payment Source (Branch Cash or Bank Account).
4. A Branch Manager approves and posts the voucher.

### 5.2 Daily Branch Closing
1. At the end of the shift, cashier opens **Daily Branch Closing**.
2. Enter physical cash breakdown by currency denomination (₹500, ₹200, ₹100, ₹50, ₹20, ₹10).
3. The system compares physical counted cash against expected cash:
   - Expected Cash = Opening Float + Cash Sales + Customer Cash Receipts - Cash Expenses - Cash Supplier Payments.
4. Any overage or shortage is displayed.
5. Cashier submits the closing report; Manager reviews and seals the business day.

---

## 6. General Ledger & Bank Reconciliation

### 6.1 General Ledger & Trial Balance
- Every financial transaction (Sale, Purchase, Expense, Receipt, Payment) automatically generates a balanced, double-entry journal voucher in the General Ledger.
- The **Trial Balance** and **Profit & Loss Summary** can be viewed company-wise or consolidated at any time.

### 6.2 Bank Reconciliation
1. Navigate to **Cash & Bank -> Bank Reconciliation**.
2. Select Bank Account and upload bank statement (CSV format).
3. The reconciliation engine matches imported bank lines against system payment records by date, reference number, and amount.
4. Mark matched items as **Reconciled**. Unmatched entries remain flagged for investigation.

---

## 7. GST Reporting & Compliance Preparation

### 7.1 Generating GST Reports
1. Go to **GST Compliance -> Reports**.
2. Select Company (Reports are strictly segregated by GSTIN: `33EXLPS0720R1ZW` vs `33EXLPS0720R2ZV`).
3. Select return period (Month/Quarter).
4. View or export:
   - **GSTR-1:** B2B Invoices, B2C Large, B2C Small, Credit/Debit Notes, HSN Summary.
   - **GSTR-3B:** Summary of Outward Taxable Supplies and Eligible Input Tax Credit (ITC).
   - **Tax Audit Register:** Complete transaction audit log for GST filing preparation.
