using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Organization;

public class BusinessProfileTemplate
{
    public BusinessProfileType ProfileType { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool BarcodeMandatory { get; set; }
    public string DefaultPrintFormat { get; set; } = "THERMAL_80MM";
    public List<string> DefaultUnits { get; set; } = new();
    public List<string> DefaultAttributeNames { get; set; } = new();
    public List<string> DefaultModuleCodes { get; set; } = new();
    public string DefaultDocumentMode { get; set; } = "GST_INVOICE";

    public static List<BusinessProfileTemplate> GetStandardTemplates()
    {
        return new List<BusinessProfileTemplate>
        {
            new()
            {
                ProfileType = BusinessProfileType.PaintRetail,
                DisplayName = "Paint Retail & Dealership",
                Description = "Optimized for paint shops, shade tinting, volume variants (1L, 4L, 10L, 20L), finish and color attributes. Fast manual search and optional barcode.",
                BarcodeMandatory = false,
                DefaultPrintFormat = "THERMAL_80MM",
                DefaultUnits = new() { "Litre (L)", "Millilitre (ml)", "Kilogram (kg)", "Gram (g)", "Piece (pc)" },
                DefaultAttributeNames = new() { "Volume / Packing", "Colour / Base", "Finish (Matt/Gloss/Satin)", "Shade Code" },
                DefaultModuleCodes = new() { "GST_BILLING", "MANUAL_SEARCH", "CUSTOMER_CREDIT", "EXCEL_IMPORT", "ADVANCED_REPORTS" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.ElectricalRetail,
                DisplayName = "Electrical Retail & Contracting",
                Description = "Optimized for electrical goods, cable coils (per metre), wattage, voltage, brand warranties and contractor credit.",
                BarcodeMandatory = false,
                DefaultPrintFormat = "A4_INVOICE",
                DefaultUnits = new() { "Piece (pc)", "Metre (m)", "Roll / Coil", "Box", "Set" },
                DefaultAttributeNames = new() { "Wattage (W)", "Voltage (V)", "Length (m)", "Color", "Model Number" },
                DefaultModuleCodes = new() { "GST_BILLING", "MANUAL_SEARCH", "CUSTOMER_CREDIT", "DECIMAL_QUANTITIES", "EXCEL_IMPORT" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.PlumbingRetail,
                DisplayName = "Plumbing & Sanitaryware Retail",
                Description = "Designed for pipes, fittings, valves, sanitary fixtures with diameter, material, and connection types.",
                BarcodeMandatory = false,
                DefaultPrintFormat = "A4_INVOICE",
                DefaultUnits = new() { "Piece (pc)", "Metre (m)", "Foot (ft)", "Bundle", "Set" },
                DefaultAttributeNames = new() { "Diameter / Size (mm/inch)", "Material (PVC/CPVC/UPVC/Brass)", "Pressure Rating", "Fitting Type" },
                DefaultModuleCodes = new() { "GST_BILLING", "MANUAL_SEARCH", "CUSTOMER_CREDIT", "EXCEL_IMPORT" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.HardwareRetail,
                DisplayName = "Hardware & Tools Store",
                Description = "Heavy duty retail for hand tools, fasteners, adhesives, architectural hardware, sold by weight or count without barcodes.",
                BarcodeMandatory = false,
                DefaultPrintFormat = "THERMAL_80MM",
                DefaultUnits = new() { "Piece (pc)", "Kilogram (kg)", "Packet (pkt)", "Dozen", "Box" },
                DefaultAttributeNames = new() { "Material / Grade", "Dimensions / Gauge", "Thread Type", "Finish" },
                DefaultModuleCodes = new() { "GST_BILLING", "MANUAL_SEARCH", "CUSTOMER_CREDIT", "DECIMAL_QUANTITIES" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.Supermarket,
                DisplayName = "Supermarket & Grocery",
                Description = "High-speed barcode scanning, weighing scale integration, FMCG batch numbers and expiry date management.",
                BarcodeMandatory = true,
                DefaultPrintFormat = "THERMAL_80MM",
                DefaultUnits = new() { "Piece (pc)", "Kilogram (kg)", "Gram (g)", "Pack", "Litre (L)" },
                DefaultAttributeNames = new() { "Net Weight / Volume", "Batch Number", "Mfg Date", "Expiry Date" },
                DefaultModuleCodes = new() { "GST_BILLING", "BARCODE_SCANNING", "BATCH_EXPIRY", "WEIGHING_SCALE", "QUICK_CASHIER_POS" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.ElectronicsRetail,
                DisplayName = "Consumer Electronics & Appliances",
                Description = "Tracks serial numbers, IMEI, model variations, warranties and customer financing/EMI.",
                BarcodeMandatory = true,
                DefaultPrintFormat = "A4_INVOICE",
                DefaultUnits = new() { "Piece (pc)", "Set" },
                DefaultAttributeNames = new() { "Model Number", "Colour", "Storage / RAM", "Serial / IMEI Number", "Warranty Period" },
                DefaultModuleCodes = new() { "GST_BILLING", "BARCODE_SCANNING", "SERIAL_TRACKING", "CUSTOMER_CREDIT", "ADVANCED_REPORTS" },
                DefaultDocumentMode = "GST_INVOICE"
            },
            new()
            {
                ProfileType = BusinessProfileType.GeneralRetail,
                DisplayName = "General Retail Store",
                Description = "Versatile general retail supporting both manual and barcode billing, tax invoices and non-tax cash memos.",
                BarcodeMandatory = false,
                DefaultPrintFormat = "THERMAL_80MM",
                DefaultUnits = new() { "Piece (pc)", "Pack", "Box", "Kg", "Litre" },
                DefaultAttributeNames = new() { "Size", "Color", "Variant" },
                DefaultModuleCodes = new() { "GST_BILLING", "BARCODE_SCANNING", "MANUAL_SEARCH", "CUSTOMER_CREDIT" },
                DefaultDocumentMode = "GST_INVOICE"
            }
        };
    }
}
