# PERFORMANCE AUDIT – ADITYA POS SYSTEM
**Date:** 2026-11-23  
**Status:** Audit & Baseline Phase (Code modifications pending user approval)  
**System Scope:** Full-Stack (PostgreSQL 16, EF Core 7, ASP.NET Core 7 Web API, React 18 SPA)

---

## 1. Executive Summary

A comprehensive performance and query audit was conducted across the Aditya POS system. The system currently functions correctly and passes all 41 test suites. However, as the product database scales to hundreds of thousands or millions of records (especially in a multi-branch retail environment across paints, electricals, plumbing, and hardware), several critical architectural and query-level bottlenecks will degrade throughput and responsiveness unless optimized.

### Top Critical Bottlenecks Identified

1. **Dashboard & Reporting In-Memory Data Pulls (Critical):**
   `ReportingService.GetOwnerDashboardMetricsAsync` loads **all historical completed sales**, **all sale line items**, and **all branch stocks** into application memory (`.ToListAsync()`), performing in-memory LINQ sums, groupings, and profit calculations. On a database with 100,000+ sales and 500,000 items, this will trigger Out-Of-Memory (OOM) crashes and multi-second delays.
2. **Sequential Scans on Barcode & Product Lookups (High):**
   `ProductVariants.PrimaryBarcode` has **no index**. Scanning a barcode in POS forces a full sequential table scan across all product variants. Furthermore, debounced product search uses unindexed `LOWER(x) LIKE '%term%'` across 6 joined tables without trigram (`pg_trgm`) index support.
3. **Missing `AsNoTracking()` Across Read Queries (High):**
   Every single read query in `ProductRepository`, `ReportingService`, `InventoryService`, and `SaleRepository` tracks entities in EF Core change tracker memory, adding significant CPU and memory overhead during high-volume cashier lookups.
4. **Missing Server-Side Pagination in Catalogue Frontend (High):**
   `ProductsPage.tsx` fetches products without sending `page` / `pageSize` query parameters, and calculates department product counts in-memory from the first page of 50 records rather than querying true database counts.
5. **Redundant Repetitive Metadata Round-Trips (Medium):**
   Static reference tables (`Categories`, `Brands`, `Units`, `TaxRates`) are repeatedly fetched over the network on page navigation with zero cache headers or in-memory caching.

---

## 2. Baseline Measurements (Pre-Optimization)

Measured against live Dockerized PostgreSQL 16 and ASP.NET Core API on local test dataset:

| Measurement Metric | Existing Baseline | Target Optimized | Primary Bottleneck |
| :--- | :--- | :--- | :--- |
| **Barcode Lookup (`/products/lookup?barcode=...`)** | **~448 ms** (Seq Scan) | **< 15 ms** (Index Scan) | Missing index on `ProductVariants.PrimaryBarcode` |
| **Product Substring Search (`/products/lookup?search=...`)** | **~448 ms** (Seq Scan) | **< 35 ms** (GIN Trigram) | Unindexed `LIKE '%term%'` leading wildcard join |
| **Owner Dashboard Metrics (`/dashboard/metrics`)** | **~281 ms** (In-memory LINQ) | **< 40 ms** (SQL Aggregates) | Entire sales & stock history pulled into C# RAM |
| **Product Listing (`/products?pageSize=50`)** | **~56 ms** | **< 20 ms** | Missing `AsNoTracking()`, unnecessary Include chains |
| **Stock Levels API (`/inventory/stock-levels`)** | **~49 ms** | **< 20 ms** | Missing `AsNoTracking()`, multi-table entity joins |
| **Sales Listing API (`/sales`)** | **~56 ms** | **< 20 ms** | Missing `AsNoTracking()`, wide eager loading |
| **Automated Test Suite (`AdityaPos.Tests`)** | **41/41 Passed (5.0s)** | **41/41 Passed** | Maintain 100% test pass rate |

---

## 3. High-Level Optimization Strategy & Phasing

```mermaid
flowchart TD
    Phase1["Phase 1: PostgreSQL Indexing & Trigram Search\n(PrimaryBarcode B-Tree, pg_trgm GIN Indexes, Sales Composite Indexes)"]
    Phase2["Phase 2: EF Core & Query Optimization\n(AsNoTracking, Server-Side SQL Aggregation in Dashboard, Projection Pruning)"]
    Phase3["Phase 3: ASP.NET Core API Optimization\n(Metadata Caching, Streaming Serializer, Connection Pooling)"]
    Phase4["Phase 4: React UI Performance Optimization\n(Server-Side Pagination, Memoized Renders, Debounce Tuning)"]
    Phase5["Phase 5: Verification & Safety Guardrails\n(Run 41 Tests, Concurrency Benchmark, EXPLAIN ANALYZE Verification)"]

    Phase1 --> Phase2 --> Phase3 --> Phase4 --> Phase5
```

---

## 4. Audit Document Navigation

Detailed findings with code references, exact problems, and specific fixes are categorized in:

1. [DATABASE_QUERY_AUDIT.md](file:///Applications/Aditya-POS/docs/DATABASE_QUERY_AUDIT.md): PostgreSQL query plans, index analysis, trigram search, composite indexes.
2. [EF_CORE_AUDIT.md](file:///Applications/Aditya-POS/docs/EF_CORE_AUDIT.md): Entity Framework Core tracking, in-memory LINQ traps, projections, N+1 avoidance.
3. [REACT_PERFORMANCE_AUDIT.md](file:///Applications/Aditya-POS/docs/REACT_PERFORMANCE_AUDIT.md): React components, re-renders, debounce controls, pagination, cart state.
4. [API_PERFORMANCE_AUDIT.md](file:///Applications/Aditya-POS/docs/API_PERFORMANCE_AUDIT.md): Web API endpoints, payload sizes, caching strategies, cancellation tokens.
