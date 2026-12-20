using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Organization;

public class TenantTaxSetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public bool IsGstRegistered { get; set; } = true;
    public string? GSTIN { get; set; }
    public string? LegalBusinessName { get; set; }
    public string? TradeName { get; set; }
    public string DefaultDocumentMode { get; set; } = "GST_INVOICE"; // "GST_INVOICE" or "NON_GST_BILL"
    public bool IsTaxInclusivePricing { get; set; } = true;
    public bool IsCompositionScheme { get; set; } = false;
    public string? StateCode { get; set; } = "33"; // Default 33 for Tamil Nadu
    public string? StateName { get; set; } = "Tamil Nadu";
    public bool RequireHsnSummary { get; set; } = true;

    public Tenant? Tenant { get; set; }
}

public class TenantBranding : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string? LogoUrl { get; set; }
    public string HeaderTitle { get; set; } = string.Empty;
    public string? SubHeader { get; set; }
    public string? AddressLine { get; set; }
    public string? ContactInfo { get; set; }
    public string? GstinLabel { get; set; }
    public string? FooterNote { get; set; } = "Thank you for your business! Goods once sold will not be taken back.";
    public string? TermsAndConditions { get; set; }
    public string DefaultPrintFormat { get; set; } = "THERMAL_80MM"; // "THERMAL_80MM", "A4_INVOICE", "A5_LANDSCAPE"
    public bool ShowTaxBreakdownOnReceipt { get; set; } = true;
    public bool ShowBarcodeOnInvoice { get; set; } = true;

    public Tenant? Tenant { get; set; }
}

public class TenantInventorySetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public bool AllowNegativeStock { get; set; } = false;
    public decimal DefaultLowStockThreshold { get; set; } = 5.0m;
    public bool AutoGenerateSkuIfEmpty { get; set; } = true;
    public string SkuPrefix { get; set; } = "SKU";
    public bool BarcodeMandatory { get; set; } = false;
    public string CostingMethod { get; set; } = "FIFO"; // "FIFO", "WEIGHTED_AVERAGE"

    public Tenant? Tenant { get; set; }
}

/// <summary>
/// Centralized feature toggle controllable by Admin and Super Admin.
/// BranchId == null represents the global tenant-wide default for all branches.
/// BranchId != null represents a branch-specific override.
/// </summary>
public class BranchFeatureSetting : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string FeatureKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;

    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }
}

public record PosFeatureDefinition(
    string Key,
    string Category,
    string Label,
    string Description,
    bool DefaultEnabled = true,
    bool IsSuggested = false
);

public static class PosFeatureCatalog
{
    public static readonly IReadOnlyList<PosFeatureDefinition> All = new List<PosFeatureDefinition>
    {
        // Sales & Billing
        new("bill.create", "Sales & Billing", "Create New Bills", "Allow creating and checking out new POS bills/invoices.", true),
        new("bill.edit", "Sales & Billing", "Edit Completed Bills", "Allow editing items, customer, delivery details, and payment on existing bills without changing invoice number.", true),
        new("bill.cancel", "Sales & Billing", "Cancel / Void Bills", "Allow cancelling completed bills and reversing stock/ledger.", true),
        new("bill.hold", "Sales & Billing", "Hold & Resume Bills", "Allow parking bills temporarily and resuming later.", true),
        new("bill.discount.item", "Sales & Billing", "Item-Level Discounts", "Allow applying percentage or flat discounts per line item.", true),
        new("bill.discount.bill", "Sales & Billing", "Bill-Level Discounts", "Allow applying overall bill discount at checkout.", true),
        new("bill.price_override", "Sales & Billing", "Edit Selling Price at Counter", "Allow cashiers to adjust unit price directly in the cart.", true, true),
        new("bill.credit_sale", "Sales & Billing", "Credit (Khata) Billing", "Allow selling on credit / pay-later to registered customers.", true),
        new("bill.credit_override", "Sales & Billing", "Credit Limit Override", "Allow billing beyond a customer's credit limit with override reason.", true, true),
        new("bill.non_gst_mode", "Sales & Billing", "Non-GST Cash Memo Mode", "Allow switching billing mode between GST Tax Invoice and Non-GST Cash Memo.", true),
        new("bill.eway_vehicle", "Sales & Billing", "E-Way Bill & Vehicle Details", "Show E-Way Bill number and vehicle details fields on bills.", true),
        new("bill.whatsapp_share", "Sales & Billing", "WhatsApp Bill Share", "Allow sharing bills and reminders via WhatsApp.", true),

        // Returns & Exchanges
        new("returns.create", "Returns & Exchanges", "Process Returns & Exchanges", "Allow creating sales returns, refunds, and exchanges.", true),
        new("returns.view", "Returns & Exchanges", "View Returns History", "Allow browsing past returns and exchange records.", true),

        // Estimates & Quotations
        new("estimate.create", "Estimates & Quotations", "Create Estimates / Quotes", "Allow creating new customer quotations/estimates.", true),
        new("estimate.edit", "Estimates & Quotations", "Edit Draft Estimates", "Allow modifying draft estimates before sending.", true),
        new("estimate.delete", "Estimates & Quotations", "Delete Estimates / Quotes", "Allow deleting estimate/quotation bills (does not affect stock; hidden everywhere once deleted).", true),
        new("estimate.convert", "Estimates & Quotations", "Convert Estimate to Invoice", "Allow converting accepted quotations directly into tax invoices.", true),
        new("estimate.reports", "Estimates & Quotations", "Estimate Reports & Analytics", "Allow viewing estimate pipeline and conversion reports.", true),

        // Products & Catalogue
        new("product.create", "Products & Catalogue", "Add New Products", "Allow adding new products and SKU variants to the catalog.", true),
        new("product.edit", "Products & Catalogue", "Edit Products & Prices", "Allow editing existing products, alias names, categories, and variant prices.", true),
        new("product.delete", "Products & Catalogue", "Delete / Deactivate Products", "Allow removing or deactivating products from the catalog.", true),
        new("product.quick_add_master", "Products & Catalogue", "Quick-Add Brand / Category / Unit (+)", "Allow adding new Brands, Categories, and Units directly from the product modal.", true),
        new("product.show_purchase_cost", "Products & Catalogue", "Show Purchase Cost", "Show purchase/cost price in catalogue and stock screens (turn off to hide margins from counter staff).", true, true),
        new("product.import_excel", "Products & Catalogue", "Excel Bulk Import", "Allow bulk uploading products and stock via Excel/CSV.", true),

        // Inventory & Stock
        new("inventory.adjust", "Inventory & Stock", "Stock Adjustments (+ / -)", "Allow manual stock-in/stock-out adjustments.", true),
        new("inventory.transfer", "Inventory & Stock", "Inter-Branch Stock Transfers", "Allow requesting, dispatching, and receiving stock transfers.", true),
        new("inventory.count", "Inventory & Stock", "Physical Stock Counts", "Allow creating physical stock counts and reconciling stock.", true),

        // Customers & Khata (AR)
        new("customer.create", "Customers & Khata (AR)", "Add New Customers", "Allow registering new customers from POS or Khata.", true),
        new("customer.edit", "Customers & Khata (AR)", "Edit Customer Details", "Allow editing customer profile, phone, address, and GSTIN.", true),
        new("customer.payment_record", "Customers & Khata (AR)", "Record Customer Payments", "Allow receiving Khata payments and allocating to invoices.", true),
        new("customer.payment_reverse", "Customers & Khata (AR)", "Reverse Customer Payments", "Allow cancelling/reversing recorded customer payment receipts.", true, true),
        new("customer.credit_config", "Customers & Khata (AR)", "Configure Credit Limits & Block", "Allow changing credit limit, credit days, or blocking credit.", true, true),
        new("customer.gstin_verify", "Customers & Khata (AR)", "GSTIN API Verification", "Allow verifying customer GSTIN numbers via live API.", true),
        new("customer.statement_print", "Customers & Khata (AR)", "Print Customer Ledger Statement", "Allow printing branded ledger statements with UPI QR.", true),

        // Suppliers & Purchases
        new("supplier.manage", "Suppliers & Purchases", "Manage Suppliers", "Allow adding and editing supplier profiles and payables.", true),
        new("purchase.create", "Suppliers & Purchases", "Create Purchases / Inward", "Allow creating purchase orders and receiving inward stock.", true),

        // Expenses & Reports
        new("expense.create", "Expenses & Reports", "Record Expenses & Day Closing", "Allow entering expense vouchers and daily closing entries.", true),
        new("expense.delete", "Expenses & Reports", "Delete Expense Vouchers", "Allow deleting or voiding recorded expense entries.", true, true),
        new("report.view", "Expenses & Reports", "View Reports & GST", "Allow viewing sales, stock, P&L, and GST reports.", true),
        new("report.export", "Expenses & Reports", "Export Reports (Excel / CSV)", "Allow downloading reports as CSV or Excel files.", true, true),

        // Administration
        new("branch.settings_view", "Administration", "Branch Manager View Settings", "Allow branch managers to view store settings page (read-only).", false, true),
    };

    public static readonly IReadOnlyDictionary<string, PosFeatureDefinition> ByKey =
        All.ToDictionary(f => f.Key, StringComparer.OrdinalIgnoreCase);
}
