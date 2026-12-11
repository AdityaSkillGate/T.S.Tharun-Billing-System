using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

/// <summary>
/// Typed external HTTP client contract for GSTINAPI.in verification & stats endpoints.
/// </summary>
public interface IGstinApiClient
{
    bool IsConfigured { get; }
    Task<GstinProviderLookupResponse> LookupGstinAsync(string gstin, CancellationToken cancellationToken = default);
    Task<GstinApiUsageStatsDto?> GetUsageStatsAsync(CancellationToken cancellationToken = default);
}

public class GstinProviderLookupResponse
{
    public bool IsSuccess { get; set; }
    public int HttpStatusCode { get; set; }
    public string? Gstin { get; set; }
    public string? LegalName { get; set; }
    public string? TradeName { get; set; }
    public string? RegistrationStatus { get; set; }
    public string? TaxpayerType { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public DateTime? CancellationDate { get; set; }
    public string? RegisteredAddress { get; set; }
    public GstinStructuredAddressDto? StructuredAddress { get; set; }
    public int? CreditsRemaining { get; set; }
    public int? ResponseTimeMs { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Application service orchestrating GSTIN verification, persistence, caching, audit logging, and credit diagnostics.
/// </summary>
public interface IGstinVerificationService
{
    Task<GstinVerificationResultDto> VerifyGstinAsync(
        VerifyGstinRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<GstinVerificationHistoryDto>> GetCustomerVerificationHistoryAsync(
        Guid customerId,
        Guid? companyId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<GstinVerificationHistoryDto>> GetCompanyVerificationHistoryAsync(
        Guid? companyId,
        string? gstin,
        Guid userId,
        int limit = 100,
        CancellationToken cancellationToken = default);

    Task<GstinIntegrationDiagnosticsDto> GetIntegrationDiagnosticsAsync(
        Guid userId,
        bool includeUsageStats = false,
        CancellationToken cancellationToken = default);

    Task<GstinIntegrationDiagnosticsDto> UpdateIntegrationSettingsAsync(
        UpdateGstinIntegrationSettingsRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);
}
