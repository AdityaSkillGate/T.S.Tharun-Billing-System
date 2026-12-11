using AdityaPos.Core.Enums;

namespace AdityaPos.Core.DTOs;

public class VerifyGstinRequest
{
    public string Gstin { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public bool ForceRefresh { get; set; } = false;
}

public class GstinStructuredAddressDto
{
    public string? BuildingNumber { get; set; }
    public string? BuildingName { get; set; }
    public string? Floor { get; set; }
    public string? Street { get; set; }
    public string? Locality { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? StateCode { get; set; }
    public string? Landmark { get; set; }
    public string? Pincode { get; set; }
}

public class GstinVerificationResultDto
{
    public bool IsSuccess { get; set; }
    public string Gstin { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? TradeName { get; set; }
    public string? RegistrationStatus { get; set; }
    public GstinVerificationStatus VerificationStatus { get; set; }
    public string VerificationStatusLabel { get; set; } = "Not Yet Verified";
    public string? TaxpayerType { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public DateTime? CancellationDate { get; set; }
    public string? RegisteredAddress { get; set; }
    public GstinStructuredAddressDto? StructuredAddress { get; set; }
    public int? CreditsRemaining { get; set; }
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;
    public int? ResponseTimeMs { get; set; }
    public int HttpStatusCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string Source { get; set; } = "GSTINAPI.in";
    public bool ServedFromCache { get; set; } = false;
    public Guid? VerificationHistoryId { get; set; }
}

public class GstinVerificationHistoryDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? PerformedByUserName { get; set; }
    public string GstinQueried { get; set; } = string.Empty;
    public GstinVerificationStatus VerificationStatus { get; set; }
    public string ResultStatusLabel { get; set; } = string.Empty;
    public string? ReturnedLegalName { get; set; }
    public string? ReturnedTradeName { get; set; }
    public string? ReturnedAddress { get; set; }
    public string? ReturnedState { get; set; }
    public string? ReturnedDistrict { get; set; }
    public string? ReturnedCity { get; set; }
    public string? ReturnedPincode { get; set; }
    public string? ReturnedTaxpayerType { get; set; }
    public DateTime? ReturnedRegistrationDate { get; set; }
    public DateTime? ReturnedCancellationDate { get; set; }
    public DateTime VerifiedAt { get; set; }
    public int ApiResponseStatusCode { get; set; }
    public int? CreditsRemaining { get; set; }
    public int? ResponseTimeMs { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string Source { get; set; } = "GSTINAPI.in";
    public bool WasFromCache { get; set; }
}

public class GstinApiUsageStatsDto
{
    public bool Available { get; set; }
    public int? TotalCalls { get; set; }
    public int? SuccessCalls { get; set; }
    public int? ErrorCalls { get; set; }
    public int? CreditsUsed { get; set; }
    public DateTime? FetchedAt { get; set; }
    public string? Note { get; set; }
}

public class GstinIntegrationDiagnosticsDto
{
    public bool IsConfigured { get; set; }
    public string ConfigurationStatus { get; set; } = "Not Configured";
    public string ConnectionStatus { get; set; } = "Unknown";
    public int? LastKnownCreditsRemaining { get; set; }
    public string BalanceLabel { get; set; } = "Last reported balance";
    public DateTime? LastCreditsReportedAt { get; set; }
    public DateTime? LastSuccessfulLookupAt { get; set; }
    public DateTime? LastAttemptedLookupAt { get; set; }
    public int TotalSuccessfulLookups { get; set; }
    public int TotalFailedLookups { get; set; }
    public int LowCreditThreshold { get; set; } = 20;
    public int CriticalCreditThreshold { get; set; } = 5;
    public bool IsLowCreditWarning { get; set; }
    public bool IsCriticalCreditWarning { get; set; }
    public bool IsOutOfCredits { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public GstinApiUsageStatsDto? UsageStats { get; set; }
}

public class UpdateGstinIntegrationSettingsRequest
{
    public int LowCreditThreshold { get; set; } = 20;
    public int CriticalCreditThreshold { get; set; } = 5;
}
