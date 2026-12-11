# Aditya POS – Fast POS Billing & Invoicing Engine

## 1. Overview & Architecture

The POS Billing module is the primary operational heart of Aditya POS. Designed for high-speed counter checkout in fast-paced retail environments (paint shops, electricals, hardware, supermarkets, and general retail), it requires minimal training and guarantees zero lag.

---

## 2. Core Operational Modes

Aditya POS natively supports two legal billing document modes:

### Mode A: GST Tax Invoice
- **Full Statutory GST Breakdown:**
  - HSN / SAC Code snapshot
  - CGST (Central GST) and SGST (State GST) for intra-state sales (e.g. 9% + 9% for 18% slab)
  - IGST (Integrated GST) for inter-state sales
  - Taxable value, tax amount, and cess (where applicable)
  - Tax-inclusive pricing (reverse tax calculation: `Taxable = Gross / (1 + Rate)`) or tax-exclusive pricing
  - Customer GSTIN, B2B billing, and B2C retail invoicing

### Mode B: Non-GST Retail Cash Memo
- **Cash Memo / Retail Bill:**
  - Designed for non-GST registered retailers or non-taxable transactions
  - Generates clear, audit-compliant cash memos without showing GST tax breakdowns
  - Consecutive document sequence numbering (`MEMO/YYYY-YY/XXXX`)

---

## 3. The Unified Inventory Engine Rule

> [!IMPORTANT]
> **Both GST and Non-GST sales decrement the exact same physical stock ledger.**
> There are **never** separate stock databases for GST and non-GST sales.

```mermaid
flowchart TD
    Cart["Cashier Cart Items"]
    ModeCheck{"Document Mode?"}
    ModeA["Mode A: GST Tax Invoice (INV/2026/0001)"]
    ModeB["Mode B: Cash Memo (MEMO/2026/0001)"]
    InvEngine["Aditya Unified Inventory Engine (InventoryService.StockOutAsync)"]
    BranchStock[("BranchStock (Physical Available Stock)")]
    AuditLedger[("StockTransactions (Immutable Audit Ledger)")]

    Cart --> ModeCheck
    ModeCheck -->|GST Invoice| ModeA
    ModeCheck -->|Non-GST Bill| ModeB
    ModeA --> InvEngine
    ModeB --> InvEngine
    InvEngine -->|Negative Stock Policy Check| BranchStock
    InvEngine -->|SaleGst / SaleNonGst Entry| AuditLedger
```

---

## 4. Payment Methods & Split Payments

The POS billing system handles flexible payment methods:

1. **Cash:** Quick denomination buttons (₹100, ₹200, ₹500, ₹2000, Exact) with real-time **Change Due** calculation.
2. **UPI:** Instant dynamic QR prompt with reference/UTR transaction tracking.
3. **Card:** POS swipe / chip authorization tracking.
4. **Credit:** Unpaid balances are automatically added to the customer's `OutstandingBalance` in the accounts ledger.
5. **Split Payments:** Multi-tender billing (e.g. ₹500 Cash + ₹700 UPI) validated to match the exact grand total.

---

## 5. Hold and Resume Bill Lifecycle

In busy counters, customers often step away to pick up an additional item:
- **Hold Bill:** The cashier clicks "Hold Bill", instantly saving the active cart state under `SaleStatus.Held` without reserving or decrementing physical stock.
- **Resume Bill:** The cashier opens the Held Bills drawer, clicks "Resume", which restores all items, customer info, and discounts into the active cart, deleting the temporary held record.

---

## 6. Invoice Printing

Aditya POS supports flexible hardware output formats:
- **80mm Thermal Receipt (ESC/POS style):** Clean, compact receipt layout featuring store header, address, phone, GSTIN, invoice #, cashier name, itemized table, tax summary, payment mode, and customer footer message.
- **A4 Full Invoice:** Detailed layout suitable for B2B trade, GST tax invoices, and commercial deliveries.
- **Browser Print API:** Seamless `window.print()` trigger from the browser with `@media print` styling rules.
