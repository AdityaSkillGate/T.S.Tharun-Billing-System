# Tenant Dynamic Configuration & Business Profiles

## Overview
Aditya POS supports multiple independent retail industries without code modifications. Every tenant is provisioned with a configurable **Business Profile Template**, which defines defaults for units, dynamic product attributes, feature modules, tax handling, and POS receipt layouts.

## Standard Business Profiles
1. **Paint Retail & Dealership** (Initial Client: TS Tharun Paints)
   - Units: Litre (L), Millilitre (ml), Kilogram (kg), Gram (g), Piece (pc)
   - Dynamic Attributes: Volume/Packing, Colour/Base, Finish (Matt/Gloss/Satin), Shade Code
   - Barcode: Optional (Fast manual search default)
   - Modules: GST Billing, Manual Search, Customer Khata/Credit, Excel Import, Advanced Reports

2. **Electrical Retail & Contracting**
   - Units: Piece (pc), Metre (m), Roll/Coil, Box, Set
   - Dynamic Attributes: Wattage (W), Voltage (V), Length (m), Color, Model
   - Barcode: Optional
   - Modules: GST Billing, Decimal Quantities (sold per metre), Customer Khata

3. **Plumbing & Sanitaryware**
   - Units: Piece (pc), Metre (m), Foot (ft), Bundle, Set
   - Dynamic Attributes: Diameter/Size, Material (PVC/CPVC/UPVC/Brass), Fitting Type
   - Barcode: Optional

4. **Hardware & Tools Store**
   - Units: Piece (pc), Kilogram (kg), Packet, Box
   - Dynamic Attributes: Dimensions, Material/Grade, Finish
   - Barcode: Optional

5. **Supermarket & Grocery**
   - Units: Piece (pc), Kilogram (kg), Gram (g), Pack, Litre
   - Dynamic Attributes: Batch Number, Mfg Date, Expiry Date, Net Weight
   - Barcode: Mandatory
   - Modules: Barcode Scanning, Batch/Expiry Management, Weighing Scale Integration

6. **Consumer Electronics**
   - Units: Piece (pc), Set
   - Dynamic Attributes: Model Number, Serial/IMEI Number, Warranty Period, Color
   - Barcode: Mandatory

7. **General Retail Store**
   - Flexible general retail supporting both manual and barcode billing.

---

## Configuration Areas
- **Feature Modules:** Toggled dynamically via `/api/v1/tenant-configurations/modules`.
- **Tax & Invoicing:** Configured via `/api/v1/tenant-configurations/tax-settings`:
  - Mode A: GST Tax Invoice (with CGST/SGST/IGST breakdown and HSN summary).
  - Mode B: Non-GST Cash Memo / Retail Bill (legal retail document without GST tax breakdown).
- **Branding & Print:** Configured via `/api/v1/tenant-configurations/branding`:
  - Thermal 80mm roll, A4 formal invoice, or A5 compact slip.
  - Store receipt header, sub-header, terms & conditions, footer notes.
- **Inventory Policies:** Configured via `/api/v1/tenant-configurations/inventory-settings`:
  - `AllowNegativeStock`: Prevent or permit overselling.
  - `DefaultLowStockThreshold`: Low stock warning trigger.
  - `AutoGenerateSkuIfEmpty`: Auto-generates structured SKUs using tenant prefix.
