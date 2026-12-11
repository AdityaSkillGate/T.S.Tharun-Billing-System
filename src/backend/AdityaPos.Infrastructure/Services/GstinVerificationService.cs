using System.Text.Json;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Audit;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Services;

public class GstinVerificationService : IGstinVerificationService
{
    private static readonly TimeSpan LookupCacheDuration = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly ICompanyBranchAuthorizationService _authService;
    private readonly IGstinApiClient _gstinApiClient;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<GstinVerificationService> _logger;

    public GstinVerificationService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        ICompanyBranchAuthorizationService authService,
        IGstinApiClient gstinApiClient,
        IMemoryCache memoryCache,
        ILogger<GstinVerificationService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentTenantService = currentTenantService ?? throw new ArgumentNullException(nameof(currentTenantService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _gstinApiClient = gstinApiClient ?? throw new ArgumentNullException(nameof(gstinApiClient));
        _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private Guid RequireTenantId() =>
        _currentTenantService.TenantId
        ?? throw new UnauthorizedAccessException("Tenant context is required for GSTIN verification.");

    public static string FormatVerificationStatusLabel(GstinVerificationStatus status) => status switch
    {
        GstinVerificationStatus.VerifiedActive => "Verified – Active",
        GstinVerificationStatus.VerifiedSuspended => "Verified – Suspended",
        GstinVerificationStatus.VerifiedCancelled => "Verified – Cancelled",
        GstinVerificationStatus.VerifiedInactive => "Verified – Inactive",
        GstinVerificationStatus.NotFound => "Not Found",
        GstinVerificationStatus.VerificationFailed => "Verification Failed",
        _ => "Not Yet Verified"
    };

    private static GstinVerificationStatus MapRegistrationStatus(string? registrationStatus)
    {
        if (string.IsNullOrWhiteSpace(registrationStatus))
            return GstinVerificationStatus.VerifiedActive;

        var normalized = registrationStatus.Trim().ToLowerInvariant();
        if (normalized.Contains("suspend")) return GstinVerificationStatus.VerifiedSuspended;
        if (normalized.Contains("cancel")) return GstinVerificationStatus.VerifiedCancelled;
        if (normalized.Contains("inactive") || normalized.Contains("prov")) return GstinVerificationStatus.VerifiedInactive;
        if (normalized.Contains("active")) return GstinVerificationStatus.VerifiedActive;
        return GstinVerificationStatus.VerifiedInactive;
    }

    public async Task<GstinVerificationResultDto> VerifyGstinAsync(
        VerifyGstinRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var gstin = GstinValidator.Normalize(request.Gstin);

        // Resolve and authorize Company + Branch
        Guid companyId;
        Guid? branchId = request.BranchId;

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            await _authService.EnsureBranchAccessAsync(userId, branchId.Value, cancellationToken);
            var branch = await _context.Branches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == branchId.Value && b.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException("Branch not found.");

            if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty && branch.CompanyId != request.CompanyId.Value)
                throw new UnauthorizedAccessException("Selected branch does not belong to the specified company.");

            companyId = branch.CompanyId;
        }
        else if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
        {
            await _authService.EnsureCompanyAccessAsync(userId, request.CompanyId.Value, cancellationToken);
            companyId = request.CompanyId.Value;
        }
        else
        {
            var authorizedCompanies = await _authService.GetAuthorizedCompanyIdsAsync(userId, cancellationToken);
            if (authorizedCompanies.Count == 0)
                throw new UnauthorizedAccessException("User does not have access to any company.");
            companyId = authorizedCompanies[0];
        }

        Customer? targetCustomer = null;
        if (request.CustomerId.HasValue && request.CustomerId.Value != Guid.Empty)
        {
            targetCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value && c.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Customer {request.CustomerId.Value} not found.");

            if (targetCustomer.CompanyId.HasValue && targetCustomer.CompanyId.Value != companyId)
            {
                await _authService.EnsureCompanyAccessAsync(userId, targetCustomer.CompanyId.Value, cancellationToken);
                companyId = targetCustomer.CompanyId.Value;
            }
        }

        // 1. Validate format strictly BEFORE making any external API request
        if (!GstinValidator.IsValidFormat(gstin))
        {
            return new GstinVerificationResultDto
            {
                IsSuccess = false,
                Gstin = gstin,
                VerificationStatus = GstinVerificationStatus.VerificationFailed,
                VerificationStatusLabel = FormatVerificationStatusLabel(GstinVerificationStatus.VerificationFailed),
                HttpStatusCode = 400,
                ErrorCode = "INVALID_GSTIN_FORMAT",
                ErrorMessage = "Invalid GSTIN format. Must match standard 15-character GSTIN pattern (e.g. 33EXLPS0720R1ZW).",
                VerifiedAt = DateTime.UtcNow
            };
        }

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        var userName = user?.Username ?? user?.FullName ?? "Staff";

        // 2. Deduplicate repeated lookups within short cache window unless forceRefresh is set
        var cacheKey = $"gstin_verify:{tenantId}:{gstin}";
        if (!request.ForceRefresh && _memoryCache.TryGetValue(cacheKey, out GstinVerificationResultDto? cachedResult) && cachedResult != null)
        {
            var cachedHistory = new CustomerGstinVerificationHistory
            {
                TenantId = tenantId,
                CompanyId = companyId,
                BranchId = branchId,
                CustomerId = targetCustomer?.Id,
                PerformedByUserId = userId,
                PerformedByUserName = userName,
                GstinQueried = gstin,
                VerificationStatus = cachedResult.VerificationStatus,
                ResultStatusLabel = cachedResult.VerificationStatusLabel,
                ReturnedLegalName = cachedResult.LegalName,
                ReturnedTradeName = cachedResult.TradeName,
                ReturnedAddress = cachedResult.RegisteredAddress,
                ReturnedState = cachedResult.StructuredAddress?.State,
                ReturnedDistrict = cachedResult.StructuredAddress?.District,
                ReturnedCity = cachedResult.StructuredAddress?.City ?? cachedResult.StructuredAddress?.Locality,
                ReturnedPincode = cachedResult.StructuredAddress?.Pincode,
                ReturnedTaxpayerType = cachedResult.TaxpayerType,
                ReturnedRegistrationDate = cachedResult.RegistrationDate,
                ReturnedCancellationDate = cachedResult.CancellationDate,
                VerifiedAt = DateTime.UtcNow,
                ApiResponseStatusCode = cachedResult.HttpStatusCode,
                CreditsRemaining = cachedResult.CreditsRemaining,
                ResponseTimeMs = 0,
                ErrorCode = cachedResult.ErrorCode,
                ErrorMessage = cachedResult.ErrorMessage,
                Source = "GSTINAPI.in (Cached)",
                WasFromCache = true
            };
            await _context.CustomerGstinVerificationHistories.AddAsync(cachedHistory, cancellationToken);

            if (targetCustomer != null)
            {
                ApplyVerificationToCustomer(targetCustomer, cachedResult, "GSTINAPI.in");
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new GstinVerificationResultDto
            {
                IsSuccess = cachedResult.IsSuccess,
                Gstin = cachedResult.Gstin,
                LegalName = cachedResult.LegalName,
                TradeName = cachedResult.TradeName,
                RegistrationStatus = cachedResult.RegistrationStatus,
                VerificationStatus = cachedResult.VerificationStatus,
                VerificationStatusLabel = cachedResult.VerificationStatusLabel,
                TaxpayerType = cachedResult.TaxpayerType,
                RegistrationDate = cachedResult.RegistrationDate,
                CancellationDate = cachedResult.CancellationDate,
                RegisteredAddress = cachedResult.RegisteredAddress,
                StructuredAddress = cachedResult.StructuredAddress,
                CreditsRemaining = cachedResult.CreditsRemaining,
                VerifiedAt = cachedHistory.VerifiedAt,
                ResponseTimeMs = 0,
                HttpStatusCode = cachedResult.HttpStatusCode,
                ErrorCode = cachedResult.ErrorCode,
                ErrorMessage = cachedResult.ErrorMessage,
                Source = cachedResult.Source,
                ServedFromCache = true,
                VerificationHistoryId = cachedHistory.Id
            };
        }

        // 3. Call GSTINAPI.in through typed HttpClient
        var providerRes = await _gstinApiClient.LookupGstinAsync(gstin, cancellationToken);
        var now = DateTime.UtcNow;

        GstinVerificationStatus verificationStatus;
        if (providerRes.IsSuccess)
        {
            verificationStatus = MapRegistrationStatus(providerRes.RegistrationStatus);
        }
        else if (providerRes.HttpStatusCode == 404)
        {
            verificationStatus = GstinVerificationStatus.NotFound;
        }
        else
        {
            verificationStatus = GstinVerificationStatus.VerificationFailed;
        }

        var statusLabel = FormatVerificationStatusLabel(verificationStatus);

        var result = new GstinVerificationResultDto
        {
            IsSuccess = providerRes.IsSuccess,
            Gstin = gstin,
            LegalName = providerRes.LegalName,
            TradeName = providerRes.TradeName,
            RegistrationStatus = providerRes.RegistrationStatus,
            VerificationStatus = verificationStatus,
            VerificationStatusLabel = statusLabel,
            TaxpayerType = providerRes.TaxpayerType,
            RegistrationDate = providerRes.RegistrationDate,
            CancellationDate = providerRes.CancellationDate,
            RegisteredAddress = providerRes.RegisteredAddress,
            StructuredAddress = providerRes.StructuredAddress,
            CreditsRemaining = providerRes.CreditsRemaining,
            VerifiedAt = now,
            ResponseTimeMs = providerRes.ResponseTimeMs,
            HttpStatusCode = providerRes.HttpStatusCode,
            ErrorCode = providerRes.ErrorCode,
            ErrorMessage = providerRes.ErrorMessage,
            Source = "GSTINAPI.in",
            ServedFromCache = false
        };

        // 4. Update Tenant Integration Telemetry & Credits (never invent balance)
        var integrationStatus = await GetOrCreateIntegrationStatusAsync(tenantId, cancellationToken);
        integrationStatus.LastAttemptedLookupAt = now;

        if (providerRes.IsSuccess)
        {
            integrationStatus.TotalSuccessfulLookups += 1;
            integrationStatus.LastSuccessfulLookupAt = now;
            integrationStatus.LastErrorCode = null;
            integrationStatus.LastErrorMessage = null;
            integrationStatus.IsOutOfCredits = providerRes.CreditsRemaining.HasValue && providerRes.CreditsRemaining.Value <= 0;

            if (providerRes.CreditsRemaining.HasValue)
            {
                integrationStatus.LastKnownCreditsRemaining = providerRes.CreditsRemaining.Value;
                integrationStatus.LastCreditsReportedAt = now;
            }
        }
        else
        {
            integrationStatus.TotalFailedLookups += 1;
            integrationStatus.LastErrorCode = providerRes.ErrorCode;
            integrationStatus.LastErrorMessage = providerRes.ErrorMessage;
            if (providerRes.HttpStatusCode == 402)
            {
                integrationStatus.IsOutOfCredits = true;
                integrationStatus.LastKnownCreditsRemaining = 0;
                integrationStatus.LastCreditsReportedAt = now;
            }
        }

        // 5. Append Immutable Verification History Record (no secrets stored)
        var history = new CustomerGstinVerificationHistory
        {
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            CustomerId = targetCustomer?.Id,
            PerformedByUserId = userId,
            PerformedByUserName = userName,
            GstinQueried = gstin,
            VerificationStatus = verificationStatus,
            ResultStatusLabel = statusLabel,
            ReturnedLegalName = providerRes.LegalName,
            ReturnedTradeName = providerRes.TradeName,
            ReturnedAddress = providerRes.RegisteredAddress,
            ReturnedState = providerRes.StructuredAddress?.State,
            ReturnedStateCode = gstin[..2],
            ReturnedDistrict = providerRes.StructuredAddress?.District,
            ReturnedCity = providerRes.StructuredAddress?.City ?? providerRes.StructuredAddress?.Locality,
            ReturnedPincode = providerRes.StructuredAddress?.Pincode,
            ReturnedTaxpayerType = providerRes.TaxpayerType,
            ReturnedRegistrationDate = providerRes.RegistrationDate,
            ReturnedCancellationDate = providerRes.CancellationDate,
            VerifiedAt = now,
            ApiResponseStatusCode = providerRes.HttpStatusCode,
            CreditsRemaining = providerRes.CreditsRemaining,
            ResponseTimeMs = providerRes.ResponseTimeMs,
            ErrorCode = providerRes.ErrorCode,
            ErrorMessage = providerRes.ErrorMessage,
            Source = "GSTINAPI.in",
            WasFromCache = false
        };
        await _context.CustomerGstinVerificationHistories.AddAsync(history, cancellationToken);

        // 6. Update customer verification metadata (never overwrite display name or delivery address)
        if (targetCustomer != null)
        {
            ApplyVerificationToCustomer(targetCustomer, result, "GSTINAPI.in");
        }

        // 7. Security Audit Log (only safe non-secret metadata)
        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            UserName = userName,
            Action = "GSTIN_VERIFY",
            EntityName = targetCustomer != null ? "Customer" : "CustomerGstinVerificationHistory",
            EntityId = (targetCustomer?.Id ?? history.Id).ToString(),
            NewValuesJson = JsonSerializer.Serialize(new
            {
                companyId,
                branchId,
                gstin,
                status = statusLabel,
                httpStatusCode = providerRes.HttpStatusCode,
                creditsRemaining = providerRes.CreditsRemaining,
                errorCode = providerRes.ErrorCode
            })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        result.VerificationHistoryId = history.Id;

        // Cache only definitive lookup results (verified or not found)
        if (providerRes.IsSuccess || providerRes.HttpStatusCode == 404)
        {
            _memoryCache.Set(cacheKey, result, LookupCacheDuration);
        }

        _logger.LogInformation(
            "GSTIN verification completed for company {CompanyId} status={Status} http={HttpCode}.",
            companyId, statusLabel, providerRes.HttpStatusCode);

        return result;
    }

    private static void ApplyVerificationToCustomer(Customer customer, GstinVerificationResultDto res, string source)
    {
        customer.LastVerifiedAt = res.VerifiedAt;
        customer.LastVerificationSource = source;
        customer.VerificationStatus = res.VerificationStatus;
        customer.LastVerificationResult = res.IsSuccess
            ? res.VerificationStatusLabel
            : $"{res.VerificationStatusLabel}: {res.ErrorMessage}";

        if (res.IsSuccess)
        {
            customer.GSTINStatus = res.RegistrationStatus;
            customer.TaxpayerType = res.TaxpayerType;
            customer.RegistrationDate = res.RegistrationDate;
            customer.CancellationDate = res.CancellationDate;
            if (!string.IsNullOrWhiteSpace(res.LegalName))
                customer.LegalName ??= res.LegalName;
            if (!string.IsNullOrWhiteSpace(res.TradeName))
                customer.TradeName ??= res.TradeName;
            if (!string.IsNullOrWhiteSpace(res.RegisteredAddress))
                customer.RegisteredAddress ??= res.RegisteredAddress;
        }
    }

    public async Task<List<GstinVerificationHistoryDto>> GetCustomerVerificationHistoryAsync(
        Guid customerId,
        Guid? companyId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var authorizedCompanyIds = await _authService.GetAuthorizedCompanyIdsAsync(userId, cancellationToken);

        if (companyId.HasValue && companyId.Value != Guid.Empty && !authorizedCompanyIds.Contains(companyId.Value))
        {
            throw new UnauthorizedAccessException("Access denied: unauthorized company verification history request.");
        }

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        if (customer.CompanyId.HasValue && !authorizedCompanyIds.Contains(customer.CompanyId.Value))
        {
            throw new UnauthorizedAccessException("Access denied: customer belongs to another company.");
        }

        var query = _context.CustomerGstinVerificationHistories
            .AsNoTracking()
            .Include(h => h.Company)
            .Include(h => h.Branch)
            .Include(h => h.Customer)
            .Where(h => h.TenantId == tenantId && h.CustomerId == customerId && authorizedCompanyIds.Contains(h.CompanyId));

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(h => h.CompanyId == companyId.Value);
        }

        var rows = await query
            .OrderByDescending(h => h.VerifiedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return rows.Select(MapHistoryDto).ToList();
    }

    public async Task<List<GstinVerificationHistoryDto>> GetCompanyVerificationHistoryAsync(
        Guid? companyId,
        string? gstin,
        Guid userId,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var authorizedCompanyIds = await _authService.GetAuthorizedCompanyIdsAsync(userId, cancellationToken);

        if (companyId.HasValue && companyId.Value != Guid.Empty && !authorizedCompanyIds.Contains(companyId.Value))
        {
            throw new UnauthorizedAccessException("Access denied: unauthorized company verification history request.");
        }

        var query = _context.CustomerGstinVerificationHistories
            .AsNoTracking()
            .Include(h => h.Company)
            .Include(h => h.Branch)
            .Include(h => h.Customer)
            .Where(h => h.TenantId == tenantId && authorizedCompanyIds.Contains(h.CompanyId));

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(h => h.CompanyId == companyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(gstin))
        {
            var term = gstin.Trim().ToUpperInvariant();
            query = query.Where(h => h.GstinQueried.Contains(term));
        }

        var cappedLimit = Math.Clamp(limit, 1, 250);
        var rows = await query
            .OrderByDescending(h => h.VerifiedAt)
            .Take(cappedLimit)
            .ToListAsync(cancellationToken);

        return rows.Select(MapHistoryDto).ToList();
    }

    public async Task<GstinIntegrationDiagnosticsDto> GetIntegrationDiagnosticsAsync(
        Guid userId,
        bool includeUsageStats = false,
        CancellationToken cancellationToken = default)
    {
        await _authService.EnsureAdminAccessAsync(userId, cancellationToken);
        var tenantId = RequireTenantId();

        var status = await GetOrCreateIntegrationStatusAsync(tenantId, cancellationToken);
        var isConfigured = _gstinApiClient.IsConfigured;

        GstinApiUsageStatsDto? usageStats = null;
        if (includeUsageStats && isConfigured)
        {
            usageStats = await _gstinApiClient.GetUsageStatsAsync(cancellationToken);
        }

        var lowThreshold = status.LowCreditThreshold > 0 ? status.LowCreditThreshold : 20;
        var criticalThreshold = status.CriticalCreditThreshold > 0 ? status.CriticalCreditThreshold : 5;
        var credits = status.LastKnownCreditsRemaining;

        var isCritical = status.IsOutOfCredits || (credits.HasValue && credits.Value <= criticalThreshold);
        var isLow = isCritical || (credits.HasValue && credits.Value <= lowThreshold);

        string connectionStatus;
        if (!isConfigured)
            connectionStatus = "Not Configured";
        else if (status.IsOutOfCredits)
            connectionStatus = "Out of Credits (HTTP 402)";
        else if (!string.IsNullOrWhiteSpace(status.LastErrorCode) &&
                 (status.LastSuccessfulLookupAt == null || status.LastAttemptedLookupAt > status.LastSuccessfulLookupAt))
            connectionStatus = $"API Warning ({status.LastErrorCode})";
        else if (status.LastSuccessfulLookupAt != null)
            connectionStatus = "Connected";
        else
            connectionStatus = "Configured (Awaiting First Lookup)";

        return new GstinIntegrationDiagnosticsDto
        {
            IsConfigured = isConfigured,
            ConfigurationStatus = isConfigured ? "Configured" : "Not Configured",
            ConnectionStatus = connectionStatus,
            LastKnownCreditsRemaining = credits,
            BalanceLabel = "Last reported balance",
            LastCreditsReportedAt = status.LastCreditsReportedAt,
            LastSuccessfulLookupAt = status.LastSuccessfulLookupAt,
            LastAttemptedLookupAt = status.LastAttemptedLookupAt,
            TotalSuccessfulLookups = status.TotalSuccessfulLookups,
            TotalFailedLookups = status.TotalFailedLookups,
            LowCreditThreshold = lowThreshold,
            CriticalCreditThreshold = criticalThreshold,
            IsLowCreditWarning = isLow,
            IsCriticalCreditWarning = isCritical,
            IsOutOfCredits = status.IsOutOfCredits,
            LastErrorCode = status.LastErrorCode,
            LastErrorMessage = status.LastErrorMessage,
            UsageStats = usageStats
        };
    }

    public async Task<GstinIntegrationDiagnosticsDto> UpdateIntegrationSettingsAsync(
        UpdateGstinIntegrationSettingsRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _authService.EnsureAdminAccessAsync(userId, cancellationToken);
        var tenantId = RequireTenantId();

        if (request.LowCreditThreshold < 1 || request.LowCreditThreshold > 10000)
            throw new ArgumentException("Low credit threshold must be between 1 and 10000.");

        if (request.CriticalCreditThreshold < 0 || request.CriticalCreditThreshold > request.LowCreditThreshold)
            throw new ArgumentException("Critical credit threshold must be between 0 and the low credit threshold.");

        var status = await GetOrCreateIntegrationStatusAsync(tenantId, cancellationToken);
        status.LowCreditThreshold = request.LowCreditThreshold;
        status.CriticalCreditThreshold = request.CriticalCreditThreshold;

        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            Action = "UPDATE_GSTIN_SETTINGS",
            EntityName = "GstinIntegrationStatus",
            EntityId = status.Id.ToString(),
            NewValuesJson = JsonSerializer.Serialize(new
            {
                lowCreditThreshold = status.LowCreditThreshold,
                criticalCreditThreshold = status.CriticalCreditThreshold
            })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return await GetIntegrationDiagnosticsAsync(userId, includeUsageStats: false, cancellationToken);
    }

    private async Task<GstinIntegrationStatus> GetOrCreateIntegrationStatusAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var existing = await _context.GstinIntegrationStatuses
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (existing != null) return existing;

        var created = new GstinIntegrationStatus
        {
            TenantId = tenantId,
            LowCreditThreshold = 20,
            CriticalCreditThreshold = 5
        };
        await _context.GstinIntegrationStatuses.AddAsync(created, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return created;
    }

    private static GstinVerificationHistoryDto MapHistoryDto(CustomerGstinVerificationHistory h) => new()
    {
        Id = h.Id,
        CompanyId = h.CompanyId,
        CompanyName = h.Company?.TradeName ?? h.Company?.LegalName,
        BranchId = h.BranchId,
        BranchName = h.Branch?.Name,
        CustomerId = h.CustomerId,
        CustomerName = h.Customer?.Name,
        PerformedByUserName = h.PerformedByUserName,
        GstinQueried = h.GstinQueried,
        VerificationStatus = h.VerificationStatus,
        ResultStatusLabel = h.ResultStatusLabel,
        ReturnedLegalName = h.ReturnedLegalName,
        ReturnedTradeName = h.ReturnedTradeName,
        ReturnedAddress = h.ReturnedAddress,
        ReturnedState = h.ReturnedState,
        ReturnedDistrict = h.ReturnedDistrict,
        ReturnedCity = h.ReturnedCity,
        ReturnedPincode = h.ReturnedPincode,
        ReturnedTaxpayerType = h.ReturnedTaxpayerType,
        ReturnedRegistrationDate = h.ReturnedRegistrationDate,
        ReturnedCancellationDate = h.ReturnedCancellationDate,
        VerifiedAt = h.VerifiedAt,
        ApiResponseStatusCode = h.ApiResponseStatusCode,
        CreditsRemaining = h.CreditsRemaining,
        ResponseTimeMs = h.ResponseTimeMs,
        ErrorCode = h.ErrorCode,
        ErrorMessage = h.ErrorMessage,
        Source = h.Source,
        WasFromCache = h.WasFromCache
    };
}
