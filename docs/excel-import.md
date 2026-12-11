# Excel Migration & Opening Stock Staging Architecture

## Overview
Excel import is a mission-critical initial feature for onboarding retail clients who maintain existing product lists and physical inventory counts in spreadsheets.

In compliance with **Section 9 of the Master Development Plan**, records are **never** directly inserted into production tables without staging, strict validation, duplicate detection, and explicit administrative confirmation.

---

## The 4-Stage Import Workflow

```mermaid
flowchart TD
    A["1. Upload Spreadsheet (.xlsx / .xls / .csv)"] --> B["2. Staging in ImportJobRow Table"]
    B --> C["3. Validation & Duplicate Detection"]
    C --> D{"Errors Detected?"}
    D -- Yes --> E["Show Row-Level Errors in Preview & Staging Table"]
    D -- No --> F["All Rows Marked VALID"]
    E --> G["Administrator Confirms Import Options"]
    F --> G
    G --> H["4. Transaction-Wrapped Batch Execution"]
    H --> I["Create/Update Products & Variants"]
    H --> J["Register Product Barcodes"]
    H --> K["Post Opening Stock to StockTransaction Ledger"]
    K --> L["Update BranchStock Balance"]
```

---

## Validation & Business Rules
1. **Mandatory Fields:** Product Name, Selling Price, and Unit are enforced. Missing names or invalid negative prices are flagged immediately with row numbers.
2. **Duplicate SKU Detection:**
   - Detects duplicate SKUs within the same uploaded spreadsheet.
   - Detects collisions with existing database SKUs for the tenant.
3. **Duplicate Barcode Detection:**
   - Detects duplicate barcodes in the file and prevents conflicting barcode assignments.
4. **Auto-Resolution of References:**
   - Categories and Brands referenced in the spreadsheet are looked up by name and created automatically if they do not yet exist.
   - Standard units (e.g. `L`, `kg`, `pc`, `m`) are mapped directly to tenant `Unit` definitions.
5. **Re-import Safety & Concurrency:**
   - By default, matching SKUs are preserved to avoid unintended overwrites.
   - If the administrator explicitly enables `UpdateExistingRecords`, price and barcode updates are applied safely.

---

## Critical Inventory Requirement: Stock Ledger Integration
- **Never overwrite live stock directly:** Opening stock counts provided in spreadsheets are **never** treated as a simple integer overwrite of a stock column.
- **Auditable Ledger Entries:** Opening stock is recorded as an immutable `StockTransaction` ledger record:
  - `TransactionType = StockTransactionType.OpeningStock`
  - `QuantityIn = OpeningStockQuantity`
  - `BalanceAfter = CurrentStock + OpeningStockQuantity`
  - `ReferenceDocument = "EXCEL-IMPORT-<JobId>"`
- **BranchStock Reconciliation:** The branch current stock balance is recalculated and updated atomically within the same database transaction.

---

## Available API Endpoints
- `POST /api/v1/imports/upload` (Multipart upload, stages rows, returns row preview with errors)
- `GET /api/v1/imports/{id}/preview` (Inspect staged rows)
- `POST /api/v1/imports/execute` (Executes database transaction)
- `GET /api/v1/imports/history` (Lists past import jobs)
- `GET /api/v1/imports/templates?type=ProductMaster` (Downloads CSV template)
