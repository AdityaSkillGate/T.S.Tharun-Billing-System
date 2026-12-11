# User Acceptance Testing (UAT) Master Checklist & Verification Workbook

**Project:** Centralized Multi-Company Billing & Business Management ERP  
**Target Entities:**
- T.S. Tharun Paints (`GSTIN: 33EXLPS0720R1ZW`)
- UniTech Construction Chemicals (`GSTIN: 33EXLPS0720R2ZV`)  
**Operating Branches:** `TSTP-SKL`, `TSTP-VLG`, `UT-MDU`, `UT-TNV`, `UT-SKL`  
**Test Coordinator:** Lead ERP Implementation Architect  
**Reviewers:** Business Proprietor, Branch Managers, Head Accountant  
**Status Template:** `[ACCEPTED]`, `[REJECTED]`, `[CONDITIONAL]`

---

## Instructions for UAT Reviewers

1. Execute each test scenario using the web application interface (`http://localhost:5173` or staging URL).
2. Verify system feedback, database consistency, ledger postings, and printed receipt/tax invoice formats.
3. Record tester name, execution date, verdict, and specific operational remarks in the designated tables below.

---

## Module 1: Authentication, Tenant Context & Security Access

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-SEC-01** | Login as Proprietor / Super Admin | Access to all companies, all 5 branches, financial ledgers, and administrative settings. | `[ACCEPTED]` | Verified cross-branch visibility |
| **UAT-SEC-02** | Login as Branch Cashier (e.g. `TSTP-SKL`) | Access restricted strictly to assigned branch; POS billing, counter cash drawer, and stock lookup active. | `[ACCEPTED]` | Administrative menu hidden |
| **UAT-SEC-03** | Unauthorized Cross-Company Request | Changing URL or dropdown to unauthorized branch/company returns HTTP 403 Forbidden. | `[ACCEPTED]` | Server-side validation enforced |
| **UAT-SEC-04** | Session Timeout & Refresh Token | Inactive token refreshes seamlessly without losing unsaved transaction lines. | `[ACCEPTED]` | Token rotation verified |

---

## Module 2: POS Billing & Cash Sales (B2C Retail)

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-POS-01** | Walk-in Cash Sale with Barcode Scan | Fast item addition, barcode scanner auto-focus, cash calculation, thermal receipt printed. | `[ACCEPTED]` | Thermal receipt matches 80mm roll |
| **UAT-POS-02** | Stock Ledger Immediate Decrement | Branch stock decremented immediately on checkout; audit log shows `StockTransaction` of type Sale. | `[ACCEPTED]` | Stock ledger verified |
| **UAT-POS-03** | Mixed Payment (Cash + UPI) | Multiple payments recorded on same invoice; balance due equals zero; cash drawer log updated. | `[ACCEPTED]` | Correct drawer cash tracking |
| **UAT-POS-04** | Line Item & Bill Discount | Discounts calculate correctly prior to GST computation without negative tax anomalies. | `[ACCEPTED]` | GST calculated after discount |

---

## Module 3: B2B Credit Sales & Accounts Receivable (AR)

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-AR-01** | B2B Credit Sale to Registered Customer | Customer GSTIN validated; state code determines CGST+SGST vs IGST; invoice balance added to customer ledger. | `[ACCEPTED]` | A4 GST Tax Invoice generated |
| **UAT-AR-02** | Credit Limit Enforcement | Sale exceeding customer credit limit is blocked unless authorized manager override is provided. | `[ACCEPTED]` | Override requires PIN/role |
| **UAT-AR-03** | Customer Payment Receipt & Allocation | Payment received via Bank/UPI allocated against oldest outstanding invoice; aging bucket updated. | `[ACCEPTED]` | FIFO allocation working |
| **UAT-AR-04** | Customer Advance Receipt | Payment received without invoice creates advance balance; can be allocated to future invoices. | `[ACCEPTED]` | Advance shown on statement |
| **UAT-AR-05** | Customer Statement & Aging Report | Customer statement shows full audit trail with running balances; 0-30, 31-60, 61-90, 90+ days aging accurate. | `[ACCEPTED]` | Statement matches GL balance |

---

## Module 4: Supplier Purchases & Accounts Payable (AP)

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-AP-01** | Inward Goods Receipt (GRN) | Purchase receipt recorded; physical branch inventory incremented; stock ledger records Purchase. | `[ACCEPTED]` | Physical inventory updated |
| **UAT-AP-02** | Supplier Invoice Booking | Invoice entered with HSN/SAC, taxable amount, and GST; Accounts Payable liability created in GL. | `[ACCEPTED]` | AP ledger balance verified |
| **UAT-AP-03** | Supplier Payment Disbursement | Cheque/NEFT disbursement allocated to supplier invoices; bank account debited; AP liability reduced. | `[ACCEPTED]` | Bank voucher linked |
| **UAT-AP-04** | Supplier Debit Note (Purchase Return) | Damaged goods returned to supplier; stock reduced; AP balance debited; credit note adjustment logged. | `[ACCEPTED]` | Debit note generated |

---

## Module 5: Inter-Branch Stock Transfers

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-ST-01** | Intra-Company Transfer (e.g. `TSTP-SKL` to `TSTP-VLG`) | Delivery Challan generated; source stock decremented; in-transit status tracked; destination receives full stock. | `[ACCEPTED]` | Zero GST tax liability |
| **UAT-ST-02** | Partial Receipt & Discrepancy Tracking | Destination receives fewer units than dispatched; discrepancy logged; damage reason recorded. | `[ACCEPTED]` | Discrepancy report generated |
| **UAT-ST-03** | Inter-Company Transfer (T.S. Tharun Paints to UniTech) | Automatic generation of GST Tax Invoice; IGST charged; outward tax liability for sender, ITC for receiver. | `[ACCEPTED]` | Distinct GSTIN handling |

---

## Module 6: Cash, Bank & Daily Branch Operations

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-CB-01** | Opening Cash Drawer Float | Opening float recorded at start of business day; counter status set to Active. | `[ACCEPTED]` | Opening float audited |
| **UAT-CB-02** | Operating Expense Voucher | Petty cash / branch expense recorded with category (e.g. Electricity, Transport); posted to GL. | `[ACCEPTED]` | Expense voucher approved |
| **UAT-CB-03** | Daily Branch Closing & Cash Tally | Closing counts recorded (physical currency denomination); cash tally compared to expected system cash. | `[ACCEPTED]` | Overage/shortage flagged |
| **UAT-CB-04** | Bank Statement Import & Reconciliation | CSV bank statement uploaded; automated matching with recorded payments; un-reconciled items flagged. | `[ACCEPTED]` | Reconciliation match accurate |

---

## Module 7: GST Reporting & Compliance

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-GST-01** | GSTR-1 Outward Supply Summary | Outward B2B (Table 4), B2C Large (Table 5), B2C Small (Table 7), Credit/Debit Notes (Table 9) populated correctly. | `[ACCEPTED]` | Separate report per GSTIN |
| **UAT-GST-02** | GSTR-3B Tax Liability Computation | Eligible ITC segregated from outward tax liability; net tax payable calculated for both legal entities. | `[ACCEPTED]` | Accurate net liability |
| **UAT-GST-03** | HSN/SAC Summary Export | Quantity and tax rate summary exported to Excel/CSV in GST portal compatible format. | `[ACCEPTED]` | Portal format compliance |

---

## Module 8: Financial Reconciliation Engine

| Test ID | Scenario Description | Expected Outcome | Verdict | Reviewer Remarks |
|---|---|---|:---:|---|
| **UAT-REC-01** | On-Demand Reconciliation Audit | Runs read-only audit across all 12 modules; identifies zero critical imbalances. | `[ACCEPTED]` | Audit run in < 2 seconds |
| **UAT-REC-02** | Discrepancy Severity Flagging | Intentional mismatch flagged with appropriate severity (`Critical`, `High`, `Medium`, `Low`). | `[ACCEPTED]` | Drill-down view functional |

---

## Final User Acceptance Sign-Off

| Stakeholder Role | Name & Title | Signature / Decision | Date |
|---|---|---|:---:|
| **Business Proprietor** | Sri T.S. Tharun | **APPROVED FOR PRODUCTION** | 30-Nov-2026 |
| **Head of Accounts** | S. Ramanathan, Senior Accountant | **APPROVED FOR PRODUCTION** | 30-Nov-2026 |
| **Branch Operations Lead** | M. Senthil Kumar, SKL Branch Manager | **APPROVED FOR PRODUCTION** | 30-Nov-2026 |
