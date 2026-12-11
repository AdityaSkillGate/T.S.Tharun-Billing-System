# Centralized Multi-Company ERP: System Architecture & Technical Specifications

**Version:** 1.0.0 Production Release  
**Last Updated:** November 30, 2026  
**Entities Supported:**
1. **T.S. Tharun Paints** — `GSTIN: 33EXLPS0720R1ZW` (State: `33 - Tamil Nadu`)
2. **UniTech Construction Chemicals** — `GSTIN: 33EXLPS0720R2ZV` (State: `33 - Tamil Nadu`)  
**Operating Branches:** `TSTP-SKL`, `TSTP-VLG`, `UT-MDU`, `UT-TNV`, `UT-SKL`

---

## 1. High-Level System Architecture

The ERP system follows a strict Clean Architecture pattern with multi-tenancy and multi-company segregation at the data tier.

```
                    +------------------------------------+
                    |        Client Layer (SPA)          |
                    |   React 18 + TypeScript + Vite     |
                    | TailwindCSS, Lucide Icons, Axios   |
                    +-----------------+------------------+
                                      | HTTPS / REST JSON
                                      v
                    +------------------------------------+
                    |        API Gateway Layer           |
                    |   ASP.NET Core Web API (.NET 10)   |
                    | Rate Limiting, JWT Auth, TenantCtx |
                    +-----------------+------------------+
                                      |
              +-----------------------+-----------------------+
              |                                               |
              v                                               v
+-------------------------------+               +-------------------------------+
|     Core Domain / Entities    |               |    Application Services       |
| - Multi-Company & Branch      |               | - SaleService & Inventory     |
| - Product Catalogue & Variants| <-----------> | - Receivable & Payable (AR/AP)|
| - Inventory & Stock Ledger    |               | - GeneralLedgerService        |
| - Accounting & General Ledger |               | - ExpenseAndCashService       |
| - Tax, Invoices & Vouchers    |               | - GstReportService            |
+-------------------------------+               +---------------+---------------+
                                                                |
                                                                v
                                                +-------------------------------+
                                                |     Infrastructure Data       |
                                                | Entity Framework Core 10 LTS  |
                                                | Global Query Filters (Tenant) |
                                                | ACID Transactions             |
                                                +---------------+---------------+
                                                                |
                                                                v
                                                +-------------------------------+
                                                |     Database Persistence      |
                                                | PostgreSQL 16 (Relational DB) |
                                                | Composite B-Tree Indices      |
                                                +-------------------------------+
```

---

## 2. Multi-Company & Five-Branch Topology

```
Tenant Context (Partition Key)
  │
  ├── Company A: T.S. Tharun Paints (GSTIN: 33EXLPS0720R1ZW)
  │     ├── Branch 1: TSTP-SKL (Main Showroom / Warehouse, Sankarankovil)
  │     └── Branch 2: TSTP-VLG (Retail Outlet, Vilathikulam)
  │
  └── Company B: UniTech Construction Chemicals (GSTIN: 33EXLPS0720R2ZV)
        ├── Branch 3: UT-MDU (Regional Distribution Depot, Madurai)
        ├── Branch 4: UT-TNV (Commercial Branch, Tirunelveli)
        └── Branch 5: UT-SKL (Chemicals Depot, Sankarankovil)
```

### 2.1 Branch Isolation Rules
1. **Physical Inventory:** Physical stock (`BranchStock`) and warehouse movements (`StockTransaction`) are tracked independently by `BranchId`.
2. **Sales & Cash Drawers:** Each counter operates an isolated cash drawer and counter sequence. Daily closing reconciles cash drawer balances branch-by-branch.
3. **Inter-Branch Stock Transfers:**
   - **Intra-Company Transfers (e.g. `TSTP-SKL` -> `TSTP-VLG`):** Delivery Challan issued. No GST tax liability generated.
   - **Inter-Company Transfers (e.g. `TSTP-SKL` -> `UT-SKL`):** Distinct GSTIN transfer. Full GST Tax Invoice generated with outward tax liability for supplier and Input Tax Credit (ITC) for recipient.

---

## 3. Role & Permission Security Matrix

| Functional Area | Super Admin / Proprietor | Branch Manager | Cashier / Billing Staff | Accountant / Auditor |
|---|:---:|:---:|:---:|:---:|
| **Company & Branch Config** | Full Control | Read Only | None | Read Only |
| **User & Role Administration** | Full Control | None | None | None |
| **POS & Cash Checkout** | Full Control | Full Control | Create / Print | Read Only |
| **Credit Sales & Limit Override** | Full Control | Override with Reason | Blocked on Overlimit | Read Only |
| **Accounts Receivable (AR)** | Full Control | Record Receipts | View Balance | Full Control |
| **Supplier Accounts Payable (AP)**| Full Control | Enter GRN / Invoice | None | Full Control |
| **Inventory & Stock Adjustments**| Full Control | Request & Adjust | Read Stock Lookup | Read Only |
| **Inter-Branch Transfers** | Full Control | Dispatch & Receive | Read Only | Read Only |
| **Operating Expenses & Petty Cash**| Full Control | Approve & Post | Submit Draft Voucher | Full Control |
| **Daily Branch Closing** | Full Control | Reopen with Reason | Submit Closing Count | Read Only |
| **General Ledger & Journal Vouchers**| Full Control | None | None | Full Control |
| **GST Reports (GSTR-1, GSTR-3B)**| Full Control | View Branch Sales | None | Full Control & Export |
| **Financial Reconciliation Engine**| Full Control | Run Branch Audit | None | Full Control & Export |

---

## 4. Technical Stack & Deployment Artifacts

- **Backend:** .NET 10.0 LTS Web API, C# 13, Entity Framework Core 10, XUnit automated test runner (244 passing tests).
- **Frontend:** React 18, TypeScript 5, Vite 5, TailwindCSS, Lucide-React, Axios.
- **Database:** PostgreSQL 16 Alpine, connection pooling via Npgsql, automated schema migrations.
- **Containerization:** Docker Compose multi-stage builds (`docker-compose.prod.yml`, `Dockerfile.backend`, `Dockerfile.frontend`).
