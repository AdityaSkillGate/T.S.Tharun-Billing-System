# Known Limitations & Future Roadmap

**Project:** Centralized Multi-Company Billing & Business Management ERP  
**Release:** Phase 12 Final Release  
**Status:** Production Ready  

---

## 1. Architectural Scope & Known Limitations

| Domain | Current Implementation Status | Documented Boundary / Limitation | Operational Recommendation |
|---|---|---|---|
| **GST Filing API** | Offline / Export-Driven Compliance | System generates GSTR-1 & GSTR-3B audit registers, JSON/Excel formats, and reconciliations. Direct NIC/GSTN Government GSP API filing is not integrated. | Upload generated Excel/JSON summaries into the official GST Portal (`gst.gov.in`) or via ClearTax / Tally connector. |
| **Direct UPI QR Dynamic Display** | Static QR / External Terminal | System logs UPI payments, UTR references, and bank reconciliation. Dynamic on-screen NPCI UPI QR code generation via merchant payment gateway (e.g. Razorpay, PineLabs) is optional. | Branch cashiers display static UPI QR / POS EDC terminals and enter the UTR/TxnID into POS checkout. |
| **E-Way Bill Generation** | Threshold Alert & Export | System alerts when an inter-branch transfer or B2B sale exceeds ₹50,000 in taxable value. Direct NIC E-Way Bill API integration is not embedded. | Export the generated Delivery Challan / Tax Invoice CSV and upload to the E-Way Bill Portal (`ewaybillgst.gov.in`). |
| **Offline POS Mode** | Online Local Network Client | Frontend requires HTTP connection to local Docker backend or cloud API. Fully decoupled IndexedDB offline sync with conflict resolution is not enabled. | Keep local branch network active; in multi-branch setups, host the backend API on a reliable cloud VPS (DigitalOcean / AWS / GCP) or local LAN server. |
| **Multi-Currency** | Strict Single Currency (`INR / ₹`) | Indian Rupee (INR) with Paisa decimal precision (18, 2) is enforced across all tables and reports. | Sufficient for all domestic Tamil Nadu operations; external cross-border currency conversion is out of scope. |

---

## 2. Recommended Future Enhancements (Phase 13+ Roadmap)

1. **Govt GSTN GSP Direct Integration:**
   - Integrate with a licensed GSP (e.g., Adaequare, Masters India) for 1-click GSTR-1 upload and GSTR-2B automatic purchase matching.
2. **EDC Machine / PineLabs Android POS Integration:**
   - Direct serial/Bluetooth connection from browser to EDC payment terminal for push-to-pay credit/debit card and dynamic UPI QR generation.
3. **SMS & WhatsApp Automated Invoicing:**
   - Trigger automated WhatsApp/SMS message with PDF download link upon invoice checkout via Twilio / Gupshup API.
4. **Mobile Warehouse / Barcode Scanning App:**
   - Lightweight Flutter mobile app for physical inventory counting and barcode scanning during stock take audits and GRN receipt.
5. **AI Sales Demand Forecasting:**
   - Time-series inventory replenishment recommendations based on branch-wise historical seasonal sales data (e.g., festive season paint demand).
