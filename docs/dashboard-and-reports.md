# Dashboard & Reports Engine Architecture (Phase 7)

## Overview
Phase 7 introduces the Executive Owner Dashboard and comprehensive statutory reporting engine for the Aditya POS platform. The architecture aggregates real-time transactional data across POS sales, stock ledgers, purchase receipts, customer receivables, and supplier payables with tenant-isolated security.

---

## 1. Executive Owner Dashboard

### Real-Time Financial & Operational KPIs
The dashboard calculates 12 core operational metrics across time horizons:
1. **Today's Sales Revenue (₹):** Total gross revenue from completed sales today, with day-on-day trend percentage against yesterday.
2. **Today's Invoices & Avg Ticket Value (₹):** Number of bills cut today with live average transaction size.
3. **Month Sales MTD (₹):** Cumulative monthly sales revenue.
4. **Month Gross Profit & Margin (%):** Real-time gross margin computed as $\text{Sales Revenue} - \text{COGS}$ where $\text{COGS} = \sum (\text{Quantity} \times \text{UnitCost})$.
5. **Inventory Valuation at Cost (₹):** Total capital locked in inventory ($\sum \text{CurrentStock} \times \text{PurchasePrice}$).
6. **Inventory Valuation at Retail (₹):** Potential gross retail value ($\sum \text{CurrentStock} \times \text{SellingPrice}$).
7. **Month Inward Purchases (₹):** Total inward inventory received from suppliers this month.
8. **Active Catalog Size:** Total active billable SKUs.
9. **Customer Receivables (₹):** Total uncollected credit sales due from contractors and retail accounts.
10. **Supplier Payables (₹):** Total pending outward liabilities for inward shipments.
11. **Low Stock Alerts:** Items whose stock level is at or below the variant reorder threshold.
12. **Out of Stock Count:** Items whose physical inventory has reached 0.

### Proportional Stock Movement Horizontal Scale
Section 14 requires visual horizontal bars representing the stock lifecycle:
- **Stock In (Green):** Cumulative inward quantities from purchase receipts, opening stock, and positive reconciliations.
- **Stock Out (Red):** Cumulative outward quantities from GST and Non-GST POS billing.
- **Current Stock (Blue):** Physical available inventory balance remaining in the branch.

Each bar is rendered with proportional percentages against the item's maximum stock lifecycle volume ($\max(\text{In}, \text{Out} + \text{Current})$) to guarantee visual comparability across high-volume and low-volume SKUs.

---

## 2. Reports Engine Architecture

### Endpoints
The reporting engine exposes dedicated REST endpoints under `/api/v1/reports`:

| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/api/v1/dashboard/metrics` | Owner dashboard KPIs, stock movement bars, sales trend, payment shares. |
| `GET` | `/api/v1/reports/sales` | Detailed sales register with date range, branch, document type, and text search filters. |
| `GET` | `/api/v1/reports/inventory-valuation` | SKU-by-SKU inventory valuation at cost and retail with unrealized margin. |
| `GET` | `/api/v1/reports/gst-summary` | Statutory GST report with CGST, SGST, IGST, and HSN/SAC aggregation for GSTR-1. |
| `GET` | `/api/v1/reports/outstanding` | Customer receivable aging and supplier payable credit schedules. |
| `GET` | `/api/v1/reports/export/sales-csv` | Streaming UTF-8 CSV download for sales records. |
| `GET` | `/api/v1/reports/export/inventory-csv` | Streaming UTF-8 CSV download for inventory valuation. |

### GST Statutory Aggregation (GSTR-1 Ready)
- Mode A (GST Tax Invoices) are aggregated by `HsnCode`.
- For each HSN code, calculates total taxable value, CGST amount, SGST amount, IGST amount, and total tax collected.
- Mode B (Non-GST Cash Memos) are tracked under distinct revenue streams to avoid mixing statutory tax liabilities.

### CSV Export Streaming
All CSV exports stream UTF-8 encoded files directly from EF Core database queries with headers formatted for standard spreadsheet tools (Microsoft Excel, Google Sheets, LibreOffice Calc).

---

## 3. Automated Test Verification
Verified in `AdityaPos.Tests.DashboardAndReportingTests`:
- `GetOwnerDashboardMetrics_ComputesSales_Profit_And_StockMovementCorrectly`: Validates today sales, month sales, gross profit ($3000 - 2000 = 1000$), and stock movement quantities.
- `GetSalesReport_FiltersAndCalculatesTotalsCorrectly`: Validates date range filtering and tender methods.
- `GetGstSummaryReport_AggregatesHsnAndTaxLiabilityCorrectly`: Validates HSN-wise tax breakdown and taxable values.
- `GetOutstandingReport_ReturnsReceivablesAndPayables`: Validates customer credit dues and supplier payables.
- `ExportSalesReportCsv_ProducesValidUtf8CsvData`: Validates CSV headers and row structure.
