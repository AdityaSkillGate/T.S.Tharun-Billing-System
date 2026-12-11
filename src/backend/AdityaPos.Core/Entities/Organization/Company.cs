using AdityaPos.Core.Entities.Common;

namespace AdityaPos.Core.Entities.Organization;

public class Company : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string LegalName { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string? GSTIN { get; set; }
    public string? PAN { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; } // e.g. "33" for Tamil Nadu
    public string? Pincode { get; set; }
    public string? Country { get; set; } = "India";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string Currency { get; set; } = "INR";
    public string CurrencySymbol { get; set; } = "₹";
    public int FinancialYearStartMonth { get; set; } = 4; // April

    public Tenant? Tenant { get; set; }
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}
