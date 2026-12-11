# Aditya POS – Inventory & Purchase Management Architecture

## 1. Overview & Core Philosophy

The Inventory and Purchase Engine in Aditya POS provides a rock-solid, multi-tenant, multi-branch, audit-grade stock accounting system.

### Core Tenet: The Single Unified Ledger
Whether a transaction is:
- An Opening Stock balance import
- A Purchase Inward Receipt from an authorized supplier
- A GST B2B or B2C Tax Invoice sale
- A Non-GST Cash Memo retail transaction
- A Customer Return
- A Supplier Return (defective / damaged goods)
- A Multi-branch Transfer (Outward dispatch or Inward receipt)
- A Damage / Expiry write-off
- A Physical Stock Verification count adjustment

**Every stock change is recorded as an immutable row in the `StockTransactions` audit ledger, with automatic recalculation of running balances (`BalanceAfter`), and simultaneous real-time reconciliation with `BranchStock`.**
GST and Non-GST operations decrement the exact same physical inventory ledger.

---

## 2. Entity Relational Model

```mermaid
erDiagram
    TENANT ||--o{ BRANCH : "operates"
    BRANCH ||--o{ BRANCH_STOCK : "holds stock"
    PRODUCT_VARIANT ||--o{ BRANCH_STOCK : "quantified in"
    BRANCH ||--o{ STOCK_TRANSACTION : "audits"
    PRODUCT_VARIANT ||--o{ STOCK_TRANSACTION : "item transacted"
    
    SUPPLIER ||--o{ PURCHASE_ORDER : "supplies"
    BRANCH ||--o{ PURCHASE_ORDER : "orders for"
    PURCHASE_ORDER ||--o{ PURCHASE_ORDER_ITEM : "contains"
    
    SUPPLIER ||--o{ PURCHASE_RECEIPT : "delivers"
    BRANCH ||--o{ PURCHASE_RECEIPT : "receives in"
    PURCHASE_RECEIPT ||--o{ PURCHASE_RECEIPT_ITEM : "contains"
    
    SUPPLIER ||--o{ SUPPLIER_RETURN : "returned to"
    BRANCH ||--o{ SUPPLIER_RETURN : "dispatched from"
    
    SUPPLIER ||--o{ SUPPLIER_PAYMENT : "paid to"
    
    BRANCH ||--o{ STOCK_TRANSFER : "source / destination"
    STOCK_TRANSFER ||--o{ STOCK_TRANSFER_ITEM : "transfers"
    
    BRANCH ||--o{ STOCK_ADJUSTMENT : "adjusts"
    STOCK_ADJUSTMENT ||--o{ STOCK_ADJUSTMENT_ITEM : "specifies"
    
    BRANCH ||--o{ STOCK_COUNT : "physically verifies"
    STOCK_COUNT ||--o{ STOCK_COUNT_ITEM : "reconciles"
```

---

## 3. Stock Movements & Transaction Types

Every transaction type in `StockTransactionType` has an explicit direction:

| Transaction Type | Direction | Ledger Table Column | Typical Reference Doc | Balance Effect |
| :--- | :--- | :--- | :--- | :--- |
| `OpeningStock` | Inward | `QuantityIn` | `OPENING-JOB-001` | Balance increases |
| `PurchaseReceipt` | Inward | `QuantityIn` | `REC-20260218-0001` | Balance increases |
| `SaleGst` | Outward | `QuantityOut` | `INV/2026/001` | Balance decreases |
| `SaleNonGst` | Outward | `QuantityOut` | `MEMO/2026/001` | Balance decreases |
| `CustomerReturn` | Inward | `QuantityIn` | `RET/2026/001` | Balance increases |
| `SupplierReturn` | Outward | `QuantityOut` | `RET-20260218-0001` | Balance decreases |
| `BranchTransferOut`| Outward | `QuantityOut` | `TRF-20260218-0001` | Source balance decreases |
| `BranchTransferIn` | Inward | `QuantityIn` | `TRF-20260218-0001` | Dest balance increases |
| `StockAdjustmentPlus`| Inward | `QuantityIn` | `ADJ-20260218-0001` | Balance increases |
| `StockAdjustmentMinus`| Outward | `QuantityOut` | `ADJ-20260218-0001` | Balance decreases |
| `DamagedStock` | Outward | `QuantityOut` | `ADJ-20260218-0001` | Balance decreases |
| `ExpiredStock` | Outward | `QuantityOut` | `ADJ-20260218-0001` | Balance decreases |

---

## 4. Multi-Branch Stock Transfer Workflow

Transfers between retail branches follow a strict state machine preventing phantom inventory:

```mermaid
sequenceDiagram
    autonumber
    participant Source as Source Branch (Store A)
    participant Engine as Aditya Inventory Engine
    participant Dest as Destination Branch (Store B)

    Source->>Engine: Create Transfer Request (Draft / PendingApproval)
    Note over Engine: Status = Draft
    Source->>Engine: Dispatch Stock (TransferNumber TRF-001)
    Engine->>Engine: StockOutAsync(SourceBranch, TRF-001, BranchTransferOut)
    Note over Engine: Source stock decremented immediately.<br/>Status = Dispatched (In-Transit)
    Dest->>Engine: Receive Stock (Verify quantities)
    Engine->>Engine: StockInAsync(DestinationBranch, TRF-001, BranchTransferIn)
    Note over Engine: Destination stock incremented.<br/>Status = Received
```

---

## 5. Negative Stock Policy & Concurrency Control

Each tenant configures their negative stock behavior via `TenantInventorySetting.AllowNegativeStock`:
- **When `AllowNegativeStock == false`:**
  - If a cashier or system process attempts a `StockOutAsync` for an item where `AvailableStock < RequestedQuantity`, the system immediately rejects the transaction with `InvalidOperationException: Insufficient stock in branch`.
- **When `AllowNegativeStock == true`:**
  - For high-turnover retailers who bill incoming crates before clerical receiving entry, stock balances can temporarily run negative until the corresponding purchase invoice is posted.

---

## 6. Purchase Receiving & Supplier Accounting

1. **Inward Receiving (`POST /api/v1/purchases/receipts`)**:
   - Accepts batch numbers, manufacturing/expiry dates, received quantities, and purchase unit prices.
   - Automatically posts `StockInAsync` to `BranchStock` and records `PurchaseReceipt` in `StockTransactions`.
   - If tied to a `PurchaseOrder`, updates the PO item's `ReceivedQuantity` and automatically flags the PO as `PartiallyReceived` or `Received`.
   - Increments `Supplier.OutstandingBalance` by `TotalAmount`.
2. **Supplier Returns (`POST /api/v1/purchases/returns`)**:
   - Dispatches defective goods back to the vendor.
   - Executes `StockOutAsync` (`StockTransactionType.SupplierReturn`).
   - Automatically reduces `Supplier.OutstandingBalance`.
3. **Supplier Payments (`POST /api/v1/suppliers/{id}/payments`)**:
   - Records outgoing payments (UPI, Bank Transfer, Cheque, Cash) with transaction UTR / Reference number.
   - Automatically reconciles and decrements `Supplier.OutstandingBalance`.

---

## 7. Physical Stock Count Verification & Reconciliation

1. Store operators generate a physical verification sheet (`StockCount`).
2. Staff record actual physical quantities found on shelves.
3. System calculates `Discrepancy = PhysicalStock - SystemStock`:
   - Surplus (`Discrepancy > 0`): Highlights unaccounted stock.
   - Shortage (`Discrepancy < 0`): Highlights loss, leakage, or shrinkage.
4. With a single click (`POST /api/v1/inventory/stock-counts/{id}/reconcile`), the engine posts offsetting stock transactions (`StockAdjustmentPlus` or `StockAdjustmentMinus`) to restore ledger balance to exact physical reality.
