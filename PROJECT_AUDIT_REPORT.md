# PROJECT AUDIT REPORT (REVISED & UPDATED)
## Centralized Multi-Branch Billing ERP
### T.S. Tharun Paints & UniTech Construction Chemicals
**Report Date:** 25 November 2026 (Updated with Confirmed Client Requirements)  
**Auditor Role:** Senior Software Architect, .NET Backend Engineer, React Developer, PostgreSQL Database Architect, Retail ERP Consultant, GST Billing Specialist  
**Document Status:** Complete Technical, Functional & Architectural Audit (Confirmed Client Scope)  

---

## 1. Executive Summary

This report presents the updated and verified architectural and code audit for the **Centralized Multi-Branch Billing ERP** serving **T.S. Tharun Paints** and **UniTech Construction Chemicals**. 

Following client requirement confirmation, the business structure, shop locations, inventory model, and connectivity parameters are now finalized. In strict compliance with directives, **no application source code was modified, deleted, or rewritten during this audit**.

### Key Confirmed Business Realities:
1. **Single Proprietor, Two Legal Identities, Five Branches:**
   - **Proprietor:** T. S. Sermaraj (Primary: 97505 07565, Alt: 94878 57565)
   - **Business A (T.S. Tharun Paints):** `GSTIN: 33EXLPS0720R1ZW` operating **2 physical branches** in Sankarankovil and Vennilingapuram.
   - **Business B (UniTech Construction Chemicals):** `GSTIN: 33EXLPS0720R2ZV` operating **3 physical branches** in Madurai (Head Office), Tirunelveli, and Sankarankovil.
2. **Online-First Connectivity Confirmed (Offline Billing Deprecated):**
   - The client has confirmed that all 5 branches have reliable, continuous internet connectivity.
   - **Offline billing and offline background synchronization are NOT required.** All complex offline features (IndexedDB billing queues, offline conflict resolution, client-side sequence allocation) are removed from the mandatory scope.
   - Instead, the platform will be engineered as an **extremely robust, resilient Online-First ERP** with immediate database consistency, loading/retry states, server-side sequence generation, duplicate invoice prevention, and graceful network disruption handling.
3. **Branch-Wise Isolated Inventory Model Confirmed:**
   - Each of the 5 branches maintains its own independent stock levels (`BranchStock`).
   - Centralized visibility is provided for the owner across all 5 branches.
   - Multi-stage branch-to-branch stock transfers (Request -> Approval -> Dispatch -> Receive) are required, with distinct handling for Intra-GST (Delivery Challan) and Inter-GST (Tax Invoice) stock movements.
4. **Critical Existing Architecture Deficiencies Identified:**
   - **Hardcoded Dummy Data:** `SaleService.MapSaleDto` (lines 771–778) and `A4InvoiceModal.tsx` hardcode fake company names and a dummy GSTIN (`33AAAAA0000A1Z5`), preventing UniTech and secondary branches from billing under their legal identities.
   - **GST Bill Discount Tax Calculation Bug:** `SaleService.cs` (lines 240–258) subtracts bill-level discounts after computing GST rather than prorating discounts across taxable line items, violating Section 15(3) of the CGST Act.
   - **Missing Entity Framework Migrations:** `Program.cs` executes `context.Database.EnsureCreated()`, bypassing EF Core migrations and blocking production schema upgrades.
   - **Session & Branch Context Loss:** `/api/v1/auth/me` does not return the user's `Branches`, causing the cashier's active branch selection to vanish upon browser refresh.

---

## 2. Confirmed Business Structure & Five-Branch Mapping

Both businesses belong to the same proprietor, Mr. T. S. Sermaraj, but operate under distinct GST registrations, trade names, and physical premises.

```mermaid
flowchart TD
    Prop["Proprietor: T. S. Sermaraj\n(Phones: 97505 07565, 94878 57565)"]
    
    subgraph BusinessA["Business A: T.S. Tharun Paints\nGSTIN: 33EXLPS0720R1ZW\nEmail: t.s.tharunpaints@gmail.com"]
        B1["Branch 1: T.S. Tharun Paints – Sankarankovil\n823/3, Thiruvenkadam Road, near Gomathi Amman School\nSankarankovil – 627756"]
        B2["Branch 2: T.S. Tharun Paints – Vennilingapuram\n43/2, Nethaji Street (Nadutheru), Vennilingapuram – 627865\nLandline: 04636 290565"]
    end
    
    subgraph BusinessB["Business B: UniTech Construction Chemicals\nGSTIN: 33EXLPS0720R2ZV\nEmail: unitechmdu2013@gmail.com"]
        B3["Branch 3 (H.O.): UniTech – Madurai Head Office\nPlot No. 84, 2/617, Maahin Manzil, Senthamizh Nagar\nKaruppayurani, Madurai – 625020"]
        B4["Branch 4 (B.O.): UniTech – Tirunelveli\n26, Anbu Nagar, Swimming Pool St, Perumalpuram\nTirunelveli – 627007\nLandline: 0462 4802995"]
        B5["Branch 5 (B.O.): UniTech – Sankarankovil\nThiruvengadam Salai, near Gomathi Ambal School\nSankarankovil"]
    end

    Prop --> BusinessA
    Prop --> BusinessB
    BusinessA --> B1
    BusinessA --> B2
    BusinessB --> B3
    BusinessB --> B4
    BusinessB --> B5
```

### Confirmed Entity Master Specification

| ID | Legal Business Identity | GSTIN | Branch Name & Type | Full Physical Address | Contact Details | Recommended Invoice Prefix |
|---|---|---|---|---|---|---|
| **A-1** | T.S. Tharun Paints | `33EXLPS0720R1ZW` | **T.S. Tharun Paints – Sankarankovil** (Main Shop) | 823/3, Thiruvenkadam Road, near Gomathi Amman/Ambal Matriculation School, Sankarankovil – 627756 | Mob: 97505 07565<br>Email: `t.s.tharunpaints@gmail.com` | `TSTP-SKL/26-27/` |
| **A-2** | T.S. Tharun Paints | `33EXLPS0720R1ZW` | **T.S. Tharun Paints – Vennilingapuram** (Branch Shop) | 43/2, Nethaji Street (Nadutheru), Vennilingapuram – 627865 | Phone: 04636 290565<br>Mob: 94878 57565 | `TSTP-VLG/26-27/` |
| **B-1** | UniTech Construction Chemicals | `33EXLPS0720R2ZV` | **UniTech – Madurai Head Office** (Head Office & Depot) | Plot No. 84, 2/617, Maahin Manzil Ablock Ground Floor, Silapathikara 1st Street, Senthamizh Nagar, Karuppayurani, Madurai – 625020 | Mob: 97505 07565<br>Email: `unitechmdu2013@gmail.com` | `UT-MDU/26-27/` |
| **B-2** | UniTech Construction Chemicals | `33EXLPS0720R2ZV` | **UniTech – Tirunelveli** (Branch Office) | 26, Anbu Nagar, Swimming Pool Street, Perumalpuram, Tirunelveli – 627007 | Phone: 0462 4802995<br>Mob: 94878 57565 | `UT-TNV/26-27/` |
| **B-3** | UniTech Construction Chemicals | `33EXLPS0720R2ZV` | **UniTech – Sankarankovil** (Branch Office) | Thiruvengadam Salai, near Gomathi Ambal Matriculation Hr. Sec. School, Sankarankovil | Mob: 97505 07565<br>Alt: 94878 57565 | `UT-SKL/26-27/` |

### Product Categories Across the Two Businesses:
- **T.S. Tharun Paints Categories:** Paints (Asian Paints, Berger, Nippon Paint), Electricals & Motors (Havells), Pipe Fittings & Tools (Polyhose), Construction Chemicals, Tile Adhesives & Tile Epoxy, Sanitaryware, Thinners, Tiles Beading.
- **UniTech Construction Chemicals Categories:** Tile Adhesives, Tile Grout, Tile Epoxy Grout (Laticrete, MYK Arment, Bostik), Construction Waterproofing Chemicals (Fosroc, Sika, CCP), Sanitaryware (Somany), Pipe Fittings & Tools, Anti-Termite & Pest Control Chemicals.

---

## 3. Online-First Architecture (Revised Scope)

### Rationale:
The client confirmed all five physical locations have stable, high-speed broadband and 4G/5G backup connections. Offline billing adds massive operational complexity (offline duplicate detection, outbox queuing, conflict reconciliation, delayed GST sequence registration) that is unnecessary for this retail footprint.

### Features Explicitly Removed from Scope:
- IndexedDB billing cache & outbox storage.
- Client-side offline invoice number reservation.
- Offline stock reservation and reconciliations.
- Offline JWT authentication and PIN caching.
- Background service worker synchronization queues.

### Online-First Resilience Standards (Mandatory Priority):
1. **Strict Server-Side Atomic Sequence Generation:**
   - Every invoice number is issued inside a PostgreSQL row-level lock (`SELECT ... FOR UPDATE`) or atomic database sequence tied to `(CompanyId, BranchId, DocumentType, FinancialYear)`.
   - Prevents duplicate invoice numbers even if two billing terminals click checkout at the exact same millisecond.
2. **Idempotent Checkout Handling:**
   - Frontend POS generates a client-side transaction key (UUID) per checkout attempt. If network drops mid-request and cashier clicks retry, the server recognizes the idempotent key and returns the existing bill rather than creating a duplicate bill and deducting double stock.
3. **Graceful Loading & Network Interruption States:**
   - Clear UI spinners, disabled checkout buttons during pending server calls, and retry prompts if a connection times out.
4. **PWA Shell (Optional for UX Only):**
   - A Progressive Web App manifest may be used to allow desktop installation (dock icon, fullscreen window mode without URL bar), but all data queries remain strictly online-first.

---

## 4. Confirmed Inventory & Stock Transfer Architecture

### A. Independent Branch Inventory Model
Each physical branch maintains its own inventory record in `BranchStocks`:
- `CurrentStock`: Physical units physically on-site.
- `AllocatedStock`: Units held in parked POS bills.
- `AvailableStock`: `CurrentStock - AllocatedStock`.
- `MinStockLevel` & `ReorderPoint`: Branch-specific replenishment triggers.

Under no circumstances will a shared single stock pool be used across branches. Sankarankovil stock cannot be depleted by a billing event in Tirunelveli or Madurai.

```
[Centralized Owner Stock View]
          │
          ├── Branch 1: Tharun Paints Sankarankovil   -> BranchStock (BranchId = 1)
          ├── Branch 2: Tharun Paints Vennilingapuram -> BranchStock (BranchId = 2)
          ├── Branch 3: UniTech Madurai H.O.          -> BranchStock (BranchId = 3)
          ├── Branch 4: UniTech Tirunelveli           -> BranchStock (BranchId = 4)
          └── Branch 5: UniTech Sankarankovil         -> BranchStock (BranchId = 5)
```

### B. Confirmed Stock Transfer Workflow

Stock transfers between branches must follow a 4-step governance workflow:

```mermaid
sequenceDiagram
    autonumber
    participant Dest as Destination Branch (e.g., UT-Tirunelveli)
    participant Owner as Manager / Owner (Central)
    participant Source as Source Branch (e.g., UT-Madurai HO)
    participant Stock as PostgreSQL Inventory Engine

    Dest->>Stock: 1. Request Stock Transfer (Draft status, items & qty)
    Stock-->>Owner: Transfer Request Alert
    Owner->>Stock: 2. Approve Transfer (Approved status)
    Source->>Stock: 3. Dispatch Goods (Dispatched status)
    Note over Stock: Source available stock decremented.<br>StockTransaction: BranchTransferOut recorded.
    Dest->>Stock: 4. Receive & Verify Goods (Received status)
    Note over Stock: Destination stock incremented.<br>StockTransaction: BranchTransferIn recorded.<br>Discrepancies flagged if received < dispatched.
```

### C. Legal Distinction: Intra-GST vs. Inter-GST Transfers

1. **Intra-GST Transfer (Same Legal Entity):**
   - E.g., UniTech Madurai (Branch 3) -> UniTech Tirunelveli (Branch 4)  
     OR Tharun Paints Sankarankovil (Branch 1) -> Tharun Paints Vennilingapuram (Branch 2).
   - **Legal Requirement:** Delivery Challan under Rule 55 of CGST Rules, 2017.
   - **Tax Impact:** Zero tax liability; non-taxable internal movement.
2. **Inter-GST Transfer (Between Different Legal Entities):**
   - E.g., T.S. Tharun Paints Sankarankovil (Branch 1) -> UniTech Sankarankovil (Branch 5).
   - **Legal Requirement:** Even though operated by the same proprietor, Indian GST law treats two distinct GSTINs as **Distinct Persons** under Section 25(4) of the CGST Act.
   - **Tax Impact:** The transfer must be billed on a **GST Tax Invoice** charging CGST + SGST (intrastate within Tamil Nadu). The receiving entity claims Input Tax Credit (ITC). If invoice value exceeds ₹50,000, an e-Way bill is mandatory.

---

## 5. Technology Stack and Versions

The project uses the following inspected stack:

| Component | Framework / Tool | Actual Version Inspected | Notes |
|---|---|---|---|
| Backend Framework | ASP.NET Core Web API | `net7.0` (7.0.410 runtime) | Requires upgrade to `.net8.0` LTS |
| ORM | Entity Framework Core | 7.0.11 | `EnsureCreated()` to be replaced by Migrations |
| Database Engine | PostgreSQL | 16-alpine (Docker) | Relational multi-branch schema |
| Security | JWT Bearer & BCrypt | 7.0.11 / BCrypt.Net 4.0.3 | Token generation & claims |
| Frontend Framework | React 18 | 18.2.0 | TypeScript 5.2.2 |
| Build Tool | Vite | 5.1.6 | `@vitejs/plugin-react` |
| Styling | Tailwind CSS | 3.4.1 | PostCSS 8.4.38, Autoprefixer |
| Icons | Lucide React | 0.359.0 | Clean SVG icon set |
| HTTP Client | Axios | 1.6.8 | Centralized client with interceptors |
| Test Framework | xUnit | 2.4.2 | 41 Passing unit tests |

---

## 6. Existing Project Folder Structure

```text
c:\Users\hp\Downloads\Aditya-POS\Aditya-POS\
├── .github\workflows\ci-cd.yml
├── docs\                               # Architecture and performance specs
├── scripts\
│   ├── backup-database.sh              # pg_dump backup script
│   └── restore-database.sh             # pg_restore recovery script
├── src\
│   ├── backend\                        # .NET 7 Clean Architecture Solution
│   │   ├── AdityaPos.sln
│   │   ├── AdityaPos.Api\              # API Entrypoint, 16 Controllers, Middleware
│   │   ├── AdityaPos.Core\             # Entities, DTOs, Enums, Service Contracts
│   │   ├── AdityaPos.Infrastructure\   # EF Core DbContext, Repositories, Services
│   │   │   ├── Data\AppDbContext.cs
│   │   │   └── Data\DatabaseSeeder.cs   # Monolithic startup seed file
│   │   └── AdityaPos.Tests\            # 41 xUnit Integration & Unit Tests
│   └── frontend\                       # React 18 TypeScript Single Page Application
│       ├── src\
│       │   ├── api\client.ts           # Axios client with JWT interceptor
│       │   ├── components\             # A4 Invoice Modal, TopHeader, Sidebar
│       │   ├── context\AuthContext.tsx # User and Branch state
│       │   ├── pages\                  # Dashboard, POS, Products, Inventory, Purchases
│       │   ├── App.tsx                 # Main layout & view switcher
│       │   └── main.tsx
│       ├── package.json
│       ├── tailwind.config.js
│       └── vite.config.ts
├── Dockerfile.backend
├── docker-compose.yml
└── plan.md                             # Original master plan
```

---

## 7. Current Application Architecture & Code Findings

### A. Backend Architecture Findings:
- **Clean Layering:** Clean separation between `AdityaPos.Core` (domain), `AdityaPos.Infrastructure` (data access/EF Core), `AdityaPos.Api` (controllers), and `AdityaPos.Tests`.
- **Repository Pattern & UnitOfWork:** Implemented across `ProductRepository`, `SaleRepository`, `StockRepository`, `CustomerRepository`.
- **Unified Inventory Engine:** Real-time stock movements atomically update both snapshot (`BranchStocks`) and ledger (`StockTransactions`).
- **Deficiencies:**
  1. `EnsureCreated()` in `Program.cs` (line 144) prevents standard migrations.
  2. `SaleService.cs` hardcodes TS Tharun Paints dummy details in `MapSaleDto` (lines 771–778).
  3. Bill-level discount calculation in `SaleService.cs` (lines 240–258) fails to prorate taxable values before computing tax.
  4. `TenantResolutionMiddleware.cs` allows tenant spoofing via unvalidated `X-Tenant-ID` headers.
  5. `AuthController.cs` omits `Branches` from `/api/v1/auth/me`.

### B. Frontend Architecture Findings:
- **State & View Routing:** State-based view switcher in `App.tsx` (`currentView`) rather than React Router DOM.
- **POS Billing (`PosBillingPage.tsx`):** Complete, responsive 1,519-line terminal component supporting barcode entry, debounced product lookup, hold/resume bills, and split payments.
- **A4 Invoice Printing (`A4InvoiceModal.tsx`):** Functional printing modal with hidden iframe rendering, but hardcodes fallback strings for company and GSTIN.
- **Deficiencies:**
  1. No URL-based routing (browser back/forward breaks).
  2. No 80mm thermal receipt format.
  3. No dedicated screens for Cash Drawer, Daily Closing, Expenses, or Customer Ledger.

---

## 8. PostgreSQL Database Analysis

### Schema Verification:
The database defines 35 entities mapped via EF Core `AppDbContext`:
- **Core Entities:** `Tenants`, `Companies`, `Branches`, `Counters`, `Users`, `Roles`, `Permissions`.
- **Catalogue:** `Products`, `ProductVariants`, `Categories`, `SubCategories`, `Brands`, `Units`, `TaxRates`.
- **Inventory:** `BranchStocks`, `StockTransactions`, `StockAdjustments`, `StockTransfers`, `StockCounts`, `StockAlerts`.
- **Sales & Purchases:** `Sales`, `SaleItems`, `SalePayments`, `SalesReturns`, `Suppliers`, `PurchaseOrders`, `PurchaseReceipts`.

### Schema Modifications Required for Confirmed Scope:
1. **`Sales` Table:**
   - Add `CompanyId` (UUID, NOT NULL, FK to `Companies`).
   - Add `SellerGstin` (VARCHAR(15), NOT NULL).
   - Add `SellerTradeName` (VARCHAR(150), NOT NULL).
   - Add `SellerLegalName` (VARCHAR(150), NOT NULL).
   - Add `IdempotencyKey` (UUID, NULLABLE, Unique Index).
2. **`InvoiceSequences` Table:**
   - Add `CompanyId` (UUID, NOT NULL, FK to `Companies`).
   - Compound Unique Index: `(TenantId, CompanyId, BranchId, DocumentType, FinancialYear)`.
3. **`StockTransfers` Table:**
   - Add `IsInterCompany` (BOOLEAN, DEFAULT FALSE).
   - Add `InterCompanyInvoiceId` (UUID, NULLABLE, FK to `Sales`).
4. **`Expenses` & `ExpenseCategories` Tables (New):**
   - Track branch overheads (Rent, Electricity, Labor, Transport, Petty Cash).
5. **`CashRegisters` & `DailyClosings` Tables (New):**
   - Track opening cash float, cash additions/drops, and day-end Z-reports.

---

## 9. Module-by-Module Functionality Status (Updated)

### Development Progress Table (Online-First Scope)

| # | Module | Frontend | Backend | Database | Status (Online-First) | Notes & Verification Evidence |
|:---:|---|:---:|:---:|:---:|:---:|---|
| 1 | Authentication & User Management | PARTIAL | PARTIAL | COMPLETED | **PARTIALLY COMPLETED** | Login works; `/me` branch loss bug needs fix; add cashier management UI. |
| 2 | Owner Administration | COMPLETED | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Dashboard shows revenue/profit; needs multi-GSTIN toggle (Tharun vs UniTech). |
| 3 | Branch Management | PARTIAL | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Branch CRUD works; update seed to 5 confirmed shops; link to proper CompanyId. |
| 4 | GST Registration Management | NOT IMPL | PARTIAL | PARTIAL | **NEEDS CORRECTION** | Multi-business configuration: Company table exists; needs UI & dynamic mapping. |
| 5 | Billing and POS | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Fast UI, cart, barcode lookup, hold/resume bills working online. |
| 6 | Invoice Generation | COMPLETED | PARTIAL | PARTIAL | **PARTIALLY COMPLETED** | Sequence generator works; add CompanyId & SellerGstin to Sale. |
| 7 | GST Calculations | PARTIAL | BROKEN | COMPLETED | **BROKEN (CRITICAL)** | Intrastate/Interstate split works; bill discount tax recalculation is legally incorrect. |
| 8 | Product Catalogue | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Full product, variant, unit, price, and dynamic attribute management working. |
| 9 | Categories & Variants | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Paint, Electrical, Plumbing, Chemical department tagging implemented. |
| 10 | Barcode Functionality | PARTIAL | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Barcode scan lookup works; barcode sticker printing missing. |
| 11 | Inventory Management | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Unified stock ledger (`BranchStock` + `StockTransaction`) fully functional. |
| 12 | Branch-Wise Stock | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Fully isolated stock counts and reorder levels per branch. |
| 13 | Stock Transfers | COMPLETED | PARTIAL | COMPLETED | **PARTIALLY COMPLETED** | Request -> Dispatch -> Receive works; needs Inter-GST Tax Invoice integration. |
| 14 | Purchase Management | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | POs and Inward Goods Receipts increment stock and update supplier dues. |
| 15 | Supplier Management | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Supplier directory, credit terms, payment tracking fully implemented. |
| 16 | Customer Management | PARTIAL | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Inline POS customer search & add work; add dedicated customer master page. |
| 17 | Credit Sales & Khata | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Credit sales increase customer balance; tracked in reports and POS. |
| 18 | Sales Returns | PARTIAL | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Backend endpoint returns stock; add direct POS Return Bill button. |
| 19 | Purchase Returns | COMPLETED | COMPLETED | COMPLETED | **COMPLETED** | Supplier returns decrease stock and record reason in Purchases tab. |
| 20 | Payment Management | COMPLETED | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Cash, Card, UPI, Credit, Split supported; add dynamic UPI QR code. |
| 21 | Expenses | NOT IMPL | NOT IMPL | NOT IMPL | **NOT IMPLEMENTED** | Branch rent, electricity, transport, worker daily wages, petty cash. |
| 22 | Cash Management | NOT IMPL | NOT IMPL | NOT IMPL | **NOT IMPLEMENTED** | Opening cash float, cash drawer register, cash withdrawal logging. |
| 23 | Daily Closing (Day-End) | NOT IMPL | NOT IMPL | NOT IMPL | **NOT IMPLEMENTED** | Daily Z-report, cashier handover, physical cash reconciliation. |
| 24 | Reports & Analytics | COMPLETED | COMPLETED | COMPLETED | **PARTIALLY COMPLETED** | Sales, Valuation, GSTR-1, Outstandings work; CSV export works; P&L missing. |
| 25 | Invoice Printing | COMPLETED | COMPLETED | N/A | **PARTIALLY COMPLETED** | A4 GST print modal works; 80mm thermal receipt format missing from UI. |
| 26 | Offline Billing | N/A | N/A | N/A | **REMOVED BY CLIENT** | Confirmed unneeded; removed from mandatory roadmap. |
| 27 | Offline Data Storage | N/A | N/A | N/A | **REMOVED BY CLIENT** | Confirmed unneeded; removed from mandatory roadmap. |
| 28 | Automatic Synchronization | N/A | N/A | N/A | **REMOVED BY CLIENT** | Confirmed unneeded; removed from mandatory roadmap. |
| 29 | Backup & Recovery | PARTIAL | N/A | COMPLETED | **PARTIALLY COMPLETED** | Shell scripts exist for manual pg_dump; add automated backup cron job. |
| 30 | Audit Logs | NOT IMPL | PARTIAL | COMPLETED | **PARTIALLY COMPLETED** | Table exists; add automatic EF Core audit save interceptor. |

---

## 10. Multi-Branch Architecture Assessment (Confirmed 5 Shops)

### Architectural Audit against Confirmed Scope:
1. **Entity Separation:**
   - Currently, `Company` exists as an entity, but `DatabaseSeeder.cs` only seeds one company ("TS Tharun Paints Retailers") with fake GSTIN `33AAAAA0000A1Z5`.
   - The seeder must be updated to seed both confirmed companies:
     - Company 1: **T.S. Tharun Paints** (`GSTIN: 33EXLPS0720R1ZW`, State Code: 33)
     - Company 2: **UniTech Construction Chemicals** (`GSTIN: 33EXLPS0720R2ZV`, State Code: 33)
2. **Branch Mapping:**
   - Seed and configure the exact 5 physical branches and link them directly to their corresponding `CompanyId`.
3. **Dynamic Invoice Header Resolution:**
   - Refactor `SaleService.MapSaleDto` to dynamically read legal name, trade name, GSTIN, PAN, address, and state code directly from the associated `branch.Company` record, completely removing hardcoded fallback strings.
4. **Centralized Consolidated vs. Entity-Specific Reporting:**
   - Update `ReportsController` and `DashboardController` so the owner can:
     - View consolidated metrics (combined revenue of all 5 shops).
     - Filter specifically by T.S. Tharun Paints (Branches 1 & 2).
     - Filter specifically by UniTech Construction Chemicals (Branches 3, 4 & 5).
     - Filter down to any individual branch.

---

## 11. GST and Invoice Assessment (Confirmed Compliance Rules)

### 1. Correcting the Bill-Level Discount Defect:
Under Section 15(3) of the CGST Act, 2017:
> "The value of the supply shall not include any discount which is given before or at the time of the supply if such discount has been duly recorded in the invoice issued in respect of such supply..."

**Correct Implementation:**
When a bill discount (e.g., ₹500 or 5%) is applied, it must be prorated across all taxable line items proportional to their gross value:
$$\text{ItemAllocatedDiscount} = \text{BillDiscount} \times \left( \frac{\text{LineSubtotal}}{\text{BillSubtotal}} \right)$$
Each line item's taxable amount and resulting CGST/SGST/IGST must be computed on `NetLine = LineSubtotal - LineItemDiscount - ItemAllocatedDiscount`. This ensures recorded taxable value multiplied by tax percentage equals the tax collected.

### 2. GST Invoice Numbering Series:
In accordance with Rule 46(b) of CGST Rules, each of the 5 branches will maintain a distinct consecutive sequence not exceeding 16 characters:
- T.S. Tharun Paints – Sankarankovil: `TSTP-SKL/26-27/0001`
- T.S. Tharun Paints – Vennilingapuram: `TSTP-VLG/26-27/0001`
- UniTech – Madurai Head Office: `UT-MDU/26-27/0001`
- UniTech – Tirunelveli: `UT-TNV/26-27/0001`
- UniTech – Sankarankovil: `UT-SKL/26-27/0001`

---

## 12. Security & Code Quality Assessment

1. **Fix Tenant Header Spoofing (`TenantResolutionMiddleware.cs`):**
   Restrict `X-Tenant-ID` parsing strictly to users whose JWT claims verify `is_super_admin == "true"`.
2. **Fix Branch Context Wipe on Refresh (`AuthController.cs`):**
   In `/api/v1/auth/me`, include the user's `BranchAccesses` list mapped to `BranchAccessDto`.
3. **CORS Hardening:**
   Replace `AllowAnyOrigin()` with the exact production domain and local development ports.
4. **Runtime Support Upgrade:**
   Upgrade projects from .NET 7 (End-of-Life) to .NET 8 LTS.

---

## 13. Production Readiness Assessment

### Overall Score: **58 / 100 (Online-First Scope)**

| Dimension | Readiness Rating | Reason |
|---|:---:|---|
| Code Architecture | **Good (80%)** | Clean project structure, repository patterns, clear DTOs. |
| Test Coverage | **Moderate (65%)** | 41 passing backend unit tests. |
| Functional Completeness | **Moderate (60%)** | POS, catalog, inventory, and purchases work; cash/closing/expenses missing. |
| Multi-Business Support | **Poor (25%)** | Hardcoded dummy company details; needs 2-company & 5-branch update. |
| GST Compliance | **Failure (40%)** | Bill discount tax recalculation bug violates CGST Act Section 15(3). |
| Online Reliability | **Good (75%)** | Atomic database transactions, fast query execution. |
| Security & Runtime Support | **Moderate (50%)** | .NET 7 reached End-of-Life; header spoofing risk in middleware. |

---

## 14. Revised Priority-Based Development Roadmap

Following the client's confirmed priorities and dependencies, the project will be executed across 13 structured phases:

```mermaid
flowchart TD
    P1["Phase 1: Critical Bugs & Architecture Corrections"]
    P2["Phase 2: Business Identity, GST & 5-Branch Configuration"]
    P3["Phase 3: Branch-Wise User Permissions & Security"]
    P4["Phase 4: Online Billing & GST Invoice Generation"]
    P5["Phase 5: Product & Inventory Management"]
    P6["Phase 6: Branch Stock Transfer Workflow"]
    P7["Phase 7: Purchase & Supplier Management"]
    P8["Phase 8: Customer Credit & Payment Management"]
    P9["Phase 9: Centralized Financial Reports"]
    P10["Phase 10: Owner Dashboard & Branch Analytics"]
    P11["Phase 11: Security, Audit Trails & Backups"]
    P12["Phase 12: Advanced Analytics & Future AI Features"]
    P13["Phase 13: Testing & Production Deployment"]

    P1 --> P2 --> P3 --> P4 --> P5 --> P6 --> P7 --> P8 --> P9 --> P10 --> P11 --> P12 --> P13
```

### Phase 1: Critical Existing Bugs & Architecture Corrections
- **Objectives:** Eliminate hardcoded dummy data, fix GST calculation bug, patch security vulnerabilities, and upgrade runtime.
- **Required Changes:**
  - Upgrade solution from .NET 7 to .NET 8 LTS.
  - Remove hardcoded TS Tharun Paints strings from `SaleService.MapSaleDto` and `A4InvoiceModal.tsx`.
  - Fix GST bill-level discount calculation to prorate line-item taxable values.
  - Secure `TenantResolutionMiddleware` against unauthorized `X-Tenant-ID` spoofing.
  - Fix `/api/v1/auth/me` to include `Branches` so refreshing browser maintains branch context.
  - Convert `context.Database.EnsureCreated()` to formal Entity Framework Core Migrations (`dotnet ef migrations add InitialCreate`).
- **Dependencies:** None.
- **Completion Criteria:** All 41 existing unit tests pass on .NET 8; migrations script successfully creates schema on a clean PostgreSQL 16 database.

### Phase 2: Business Identity, GST Registration & 5-Branch Configuration
- **Objectives:** Fully configure both business identities (T.S. Tharun Paints & UniTech) and all 5 physical shops.
- **Required Changes:**
  - Update database: Add `CompanyId` and `SellerGstin` to `Sales` and `InvoiceSequences`.
  - Seed and configure both legal identities:
    - Company 1: T.S. Tharun Paints (`GSTIN: 33EXLPS0720R1ZW`)
    - Company 2: UniTech Construction Chemicals (`GSTIN: 33EXLPS0720R2ZV`)
  - Seed the exact 5 confirmed physical branches with verified addresses, phone numbers, and invoice prefixes.
  - Add company selection UI in Store Settings allowing branch assignment to the correct legal entity.
- **Dependencies:** Phase 1 complete.
- **Completion Criteria:** Cashiers can be assigned to any of the 5 branches; invoices dynamically load the correct legal business name, address, and GSTIN.

### Phase 3: Branch-Wise User Permissions & Role Security
- **Objectives:** Ensure cashiers and managers only access their assigned branches while the owner has global access.
- **Required Changes:**
  - Update `UserBranchAccess` enforcement across all inventory, billing, and purchase endpoints.
  - Add User Management UI in frontend (create cashiers, assign branches, reset passwords).
  - Enforce branch-level data filters on API controllers.
- **Dependencies:** Phase 2 complete.
- **Completion Criteria:** A cashier assigned to UniTech Tirunelveli cannot view or modify stock/sales of Tharun Paints Sankarankovil.

### Phase 4: Online Billing & GST Invoice Generation
- **Objectives:** Deliver high-speed, reliable POS billing with dual invoice layouts (A4 & 80mm thermal).
- **Required Changes:**
  - Add 80mm / 3-inch thermal POS receipt print format with customizable header/footer.
  - Implement idempotent checkout handling (`IdempotencyKey`) to prevent double-billing on network hiccups.
  - Implement server-side atomic invoice sequence generation.
  - Add POS keyboard shortcuts (F1: Search, F2: Payment, F4: Hold, F8: Cash Tender).
- **Dependencies:** Phase 3 complete.
- **Completion Criteria:** Sub-10ms cart updates, zero duplicate invoices under rapid checkout, clean A4 and thermal receipt printing.

### Phase 5: Product & Inventory Management
- **Objectives:** Refine branch-wise stock controls and catalogue management.
- **Required Changes:**
  - Configure product categories for both paint/electrical lines and construction chemical lines.
  - Implement branch stock alert thresholds and reorder point notifications.
  - Add barcode label generation and printable sticky sheet layout (50mm x 25mm).
- **Dependencies:** Phase 4 complete.
- **Completion Criteria:** Products easily searchable by brand (Asian Paints, Fosroc, Havells, Laticrete), branch stocks accurately tracked.

### Phase 6: Branch Stock Transfer Workflow
- **Objectives:** Operationalize inter-branch stock movements with legal compliance.
- **Required Changes:**
  - Implement 4-step workflow: Request -> Approve -> Dispatch -> Receive.
  - Automatic generation of Delivery Challan (Rule 55) for Intra-GST transfers.
  - Automatic generation of GST Tax Invoice for Inter-GST transfers between Tharun Paints and UniTech.
  - Transit loss / discrepancy recording during receiving.
- **Dependencies:** Phase 5 complete.
- **Completion Criteria:** Stock transferred from Madurai to Tirunelveli correctly updates inventory on dispatch and receipt with printable challan.

### Phase 7: Purchase & Supplier Management
- **Objectives:** Manage supplier master, purchase orders, inward goods receipts, and payables.
- **Required Changes:**
  - Support supplier GSTIN verification.
  - Batch number and expiry date tracking on chemical products (epoxy grout, waterproofing chemicals, thinners).
  - Inward goods receipt cost-price updating and automated stock increment.
- **Dependencies:** Phase 6 complete.
- **Completion Criteria:** Receiving goods from Fosroc or Asian Paints immediately updates branch stock and records supplier balance.

### Phase 8: Customer Credit & Payment Management
- **Objectives:** Complete customer khata (credit ledger) and payment collection.
- **Required Changes:**
  - Dedicated Customer Master screen with transaction history and outstanding balance.
  - Payment settlement workflow (recording cash/UPI received against customer credit outside POS).
  - Credit limit alerts in POS when customer balance exceeds limit.
- **Dependencies:** Phase 7 complete.
- **Completion Criteria:** Store owner can view contractor/mason khata statement and log partial credit payments with receipt generation.

### Phase 9: Centralized Financial Reports
- **Objectives:** Deliver GSTR-1, tax liability, and profit & loss reports.
- **Required Changes:**
  - GSTR-1 Summary Report filtered by GSTIN (separate returns for `33EXLPS0720R1ZW` and `33EXLPS0720R2ZV`).
  - Consolidated vs. Business-specific Sales and Inventory Valuation Reports.
  - Cashier Daily Closing (Day-End Z-Report) with cash drawer reconciliation.
  - Expenses module (Shop rent, electricity, transport, worker daily wages, petty cash).
- **Dependencies:** Phase 8 complete.
- **Completion Criteria:** 1-click export of GSTR-1 B2B and B2CS tables ready for GST portal filing.

### Phase 10: Owner Dashboard & Branch Analytics
- **Objectives:** Real-time mobile-responsive executive dashboard for Mr. T. S. Sermaraj.
- **Required Changes:**
  - Consolidated KPI view across all 5 branches (Today's Total Sales, Month Gross Profit, Stock Value, Receivables, Payables).
  - Quick entity switch: All Entities | T.S. Tharun Paints | UniTech.
  - Fast-moving vs. slow-moving product analytics.
- **Dependencies:** Phase 9 complete.
- **Completion Criteria:** Owner can monitor live daily sales of all 5 shops from any phone or laptop.

### Phase 11: Security, Audit Trails & Backups
- **Objectives:** Protect business data and ensure rapid disaster recovery.
- **Required Changes:**
  - Automated Entity Framework Core audit interceptor logging changes to `AuditLogs`.
  - Automated cron script executing daily encrypted database dumps to off-site cloud storage.
  - Role-based permission enforcement on sensitive actions (deleting bills, modifying prices, manual stock overrides).
- **Dependencies:** Phase 10 complete.
- **Completion Criteria:** Complete audit trail of bill cancellations and automated cloud backups verified.

### Phase 12: Advanced Analytics & Future AI Features
- **Objectives:** Intelligent business forecasting and customer engagement.
- **Required Changes:**
  - Automated WhatsApp/SMS PDF invoice dispatch to customers upon checkout.
  - Reorder recommendations based on historical sales velocity and supplier lead times.
  - Margin analysis by product category and brand.
- **Dependencies:** Phase 11 complete.
- **Completion Criteria:** Customers automatically receive invoice links on WhatsApp; owner receives automated low-stock reorder recommendations.

### Phase 13: Testing & Production Deployment
- **Objectives:** Rigorous multi-branch validation and live production rollout.
- **Required Changes:**
  - End-to-end testing with physical thermal printers and barcode scanners.
  - Deployment on cloud Linux VPS via Docker Compose with HTTPS (Nginx + Let's Encrypt).
  - Cashier onboarding and training.
- **Dependencies:** All previous phases complete.
- **Completion Criteria:** System running live across all 5 shops with zero downtime and verified GST billing.

---

## 15. Remaining Business Decisions to Confirm

Before initiating Phase 1 development, the following operational decisions should be confirmed with Mr. T. S. Sermaraj:

1. **Shared vs. Segregated Product Catalogue:**
   - *Option A (Single Master Catalog):* Both T.S. Tharun Paints and UniTech share a single global product database, but each branch maintains independent stock. (E.g., if Fosroc chemicals are sold in both Tharun Paints and UniTech, they use the same SKU/Product record).
   - *Option B (Segregated Catalog):* T.S. Tharun Paints and UniTech have separate product catalogues.
   - *Recommendation:* Option A is highly recommended because it simplifies owner management and avoids duplicating Asian Paints, Havells, or Fosroc master items.
2. **Inter-Company Transfer Valuation:**
   - When goods move between Tharun Paints and UniTech (different GSTINs requiring a Tax Invoice), should the transfer invoice be generated at **Purchase Cost Price** or **Cost + Nominal Margin**?
3. **Cashier Flexibility:**
   - Are cashiers strictly bound to one physical shop, or do certain staff members (or the owner) rotate between branches?
4. **Thermal Receipt Preference:**
   - Which printer model/width is installed in the shops? (Standard is 80mm / 3-inch USB/LAN thermal receipt printer).

---

**AUDIT UPDATE CONCLUSION:**  
The project scope is now crisply defined. Removing the unnecessary offline synchronization requirement eliminates significant software complexity, allowing 100% focus on building a robust, high-performance, legally compliant multi-branch retail ERP tailored to T.S. Tharun Paints and UniTech Construction Chemicals.

**AWAITING YOUR REVIEW AND WRITTEN APPROVAL BEFORE BEGINNING IMPLEMENTATION.**
