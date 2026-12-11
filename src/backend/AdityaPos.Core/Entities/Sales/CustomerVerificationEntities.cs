using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;

namespace AdityaPos.Core.Entities.Sales;

/// <summary>
/// Immutable historical evidence log for each customer GSTIN verification lookup.
/// Never stores API authorization keys or secrets.
/// </summary>
public class CustomerGstinVerificationHistory : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PerformedByUserId { get; set; }
    public string? PerformedByUserName { get; set; }

    public string GstinQueried { get; set; } = string.Empty;
    public GstinVerificationStatus VerificationStatus { get; set; } = GstinVerificationStatus.VerificationFailed;
    public string ResultStatusLabel { get; set; } = string.Empty;

    public string? ReturnedLegalName { get; set; }
    public string? ReturnedTradeName { get; set; }
    public string? ReturnedAddress { get; set; }
    public string? ReturnedState { get; set; }
    public string? ReturnedStateCode { get; set; }
    public string? ReturnedDistrict { get; set; }
    public string? ReturnedCity { get; set; }
    public string? ReturnedPincode { get; set; }
    public string? ReturnedTaxpayerType { get; set; }
    public DateTime? ReturnedRegistrationDate { get; set; }
    public DateTime? ReturnedCancellationDate { get; set; }

    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;
    public int ApiResponseStatusCode { get; set; }
    public int? CreditsRemaining { get; set; }
    public int? ResponseTimeMs { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string Source { get; set; } = "GSTINAPI.in";
    public bool WasFromCache { get; set; } = false;

    public Company? Company { get; set; }
    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
}

/// <summary>
/// Tracks last reported GSTINAPI credit balance and integration telemetry per tenant.
/// Never stores API secrets.
/// </summary>
public class GstinIntegrationStatus : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public int? LastKnownCreditsRemaining { get; set; }
    public DateTime? LastCreditsReportedAt { get; set; }
    public DateTime? LastSuccessfulLookupAt { get; set; }
    public DateTime? LastAttemptedLookupAt { get; set; }
    public int TotalSuccessfulLookups { get; set; } = 0;
    public int TotalFailedLookups { get; set; } = 0;
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public bool IsOutOfCredits { get; set; } = false;
    public int LowCreditThreshold { get; set; } = 20;
    public int CriticalCreditThreshold { get; set; } = 5;
}
