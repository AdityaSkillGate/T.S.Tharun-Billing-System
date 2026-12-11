# Dynamic Product Catalogue & Variant Architecture

## Overview
The Aditya POS product catalogue uses a single, normalized schema to support products across paint retail, electricals, plumbing, hardware, supermarkets, electronics, and general retail.

## Key Principles
1. **Single Common Database Schema:**
   - No separate tables for paints vs electricals vs supermarkets.
   - Products are categorized by `Category`, `SubCategory`, and `Brand`.
   - Inventory tracking and pricing occur at the **ProductVariant (SKU)** level.

2. **Hierarchical Structure:**
   ```
   Category → SubCategory (Optional) → Brand (Optional) → Product → ProductVariant (SKU) → Barcode (Optional)
   ```
   - *Example:*
     - **Category:** Interior Emulsion
     - **Brand:** Asian Paints
     - **Product:** Royale Luxury Emulsion (`PRD-ROYALE-LUX`, HSN: `3209`)
     - **Variants:**
       - 1 Litre (`ROY-WHT-1L`, Barcode: `8901234001015`, MRP: ₹690, Selling: ₹650)
       - 4 Litres (`ROY-WHT-4L`, Barcode: `8901234001046`, MRP: ₹2,600, Selling: ₹2,450)
       - 10 Litres (`ROY-WHT-10L`, No Barcode, MRP: ₹6,200, Selling: ₹5,800)

3. **Optional Barcode Architecture:**
   - Barcode is strictly optional.
   - Cashiers can scan standard EAN-13, Code-128, or internal barcodes with standard USB scanners.
   - Products without barcodes can be looked up instantly by product name, brand, or SKU on POS screens.

4. **Fractional / Decimal Quantities:**
   - The `Unit` entity supports decimal places (e.g. `AllowDecimals = true`, `DecimalPlaces = 2` or `3`).
   - Enables selling by **Kilograms** (e.g. 2.75 kg), **Litres** (e.g. 0.5 L), and **Metres** (e.g. 1.25 m of electrical cable or plumbing pipe).

5. **Multi-Pricing Tiers:**
   - Support for `PurchasePrice` (Cost), `SellingPrice` (Standard Retail), `MRP` (Maximum Retail Price), `WholesalePrice`, and custom tier rules.

6. **Optimized Lookup Engine:**
   - `GET /api/v1/products/lookup?query=...` executes an instant exact barcode lookup first. If no exact barcode matches, it falls back to debounced indexing across Product Name, Variant Name, and SKU.
