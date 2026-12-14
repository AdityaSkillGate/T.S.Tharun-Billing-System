using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Services;

public class GstinApiOptions
{
    public string BaseUrl { get; set; } = "https://www.gstinapi.in";
    public int TimeoutSeconds { get; set; } = 15;
    public int[] RetryDelaysMs { get; set; } = new[] { 500, 1000 };
}

public static partial class GstinValidator
{
    private static readonly Regex GstinFormatRegex = MyRegex();

    public static string Normalize(string? gstin) =>
        string.IsNullOrWhiteSpace(gstin) ? string.Empty : gstin.Trim().ToUpperInvariant();

    public static bool IsValidFormat(string? gstin)
    {
        var normalized = Normalize(gstin);
        if (normalized.Length != 15) return false;
        return GstinFormatRegex.IsMatch(normalized);
    }

    [GeneratedRegex("^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$", RegexOptions.Compiled)]
    private static partial Regex MyRegex();
}

public class GstinApiClient : IGstinApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GstinApiClient> _logger;
    private readonly GstinApiOptions _options;

    public GstinApiClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GstinApiClient> logger,
        GstinApiOptions? options = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options ?? new GstinApiOptions();

        if (_httpClient.BaseAddress == null && Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri))
        {
            _httpClient.BaseAddress = baseUri;
        }
    }

    private string? ResolveApiKey()
    {
        var fromEnv = Environment.GetEnvironmentVariable("GSTIN_API_KEY");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv.Trim().Trim('"');

        var fromEnvAlt = Environment.GetEnvironmentVariable("GstinApi__ApiKey")
            ?? Environment.GetEnvironmentVariable("GstinApiKey");
        if (!string.IsNullOrWhiteSpace(fromEnvAlt)) return fromEnvAlt.Trim().Trim('"');

        var fromConfigFlat = _configuration["GSTIN_API_KEY"];
        if (!string.IsNullOrWhiteSpace(fromConfigFlat)) return fromConfigFlat.Trim().Trim('"');

        var fromSection = _configuration["GstinApi:ApiKey"];
        if (!string.IsNullOrWhiteSpace(fromSection)) return fromSection.Trim().Trim('"');

        return null;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ResolveApiKey());

    public async Task<GstinProviderLookupResponse> LookupGstinAsync(string gstin, CancellationToken cancellationToken = default)
    {
        var normalized = GstinValidator.Normalize(gstin);
        if (!GstinValidator.IsValidFormat(normalized))
        {
            return new GstinProviderLookupResponse
            {
                IsSuccess = false,
                HttpStatusCode = StatusCodes400(),
                Gstin = normalized,
                ErrorCode = "INVALID_GSTIN_FORMAT",
                ErrorMessage = "Invalid GSTIN format. GSTIN must be a valid 15-character alphanumeric identifier."
            };
        }

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new GstinProviderLookupResponse
            {
                IsSuccess = false,
                HttpStatusCode = 503,
                Gstin = normalized,
                ErrorCode = "API_KEY_NOT_CONFIGURED",
                ErrorMessage = "GSTIN verification API key is not configured on the server."
            };
        }

        // Strict path construction: normalized is verified strictly against [0-9A-Z]{15} regex above
        var relativePath = $"/v1/gstin/{Uri.EscapeDataString(normalized)}";
        const int maxAttempts = 3;
        var sw = Stopwatch.StartNew();

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, relativePath);
                request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
                request.Headers.TryAddWithoutValidation("Accept", "application/json");
                if (!request.Headers.Contains("User-Agent"))
                {
                    request.Headers.TryAddWithoutValidation("User-Agent", "AdityaPOS-ERP/1.0");
                }

                using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
                var statusCode = (int)response.StatusCode;

                // Retry ONLY for 429 (Too Many Requests) and 502 (Bad Gateway)
                if ((statusCode == 429 || statusCode == 502) && attempt < maxAttempts)
                {
                    var delayMs = attempt - 1 < _options.RetryDelaysMs.Length
                        ? _options.RetryDelaysMs[attempt - 1]
                        : _options.RetryDelaysMs.LastOrDefault(1000);
                    _logger.LogWarning(
                        "GSTINAPI.in returned HTTP {StatusCode} on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs}ms.",
                        statusCode, attempt, maxAttempts, delayMs);

                    if (delayMs > 0)
                    {
                        await Task.Delay(delayMs, cancellationToken);
                    }
                    continue;
                }

                var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
                sw.Stop();

                if (response.IsSuccessStatusCode)
                {
                    return ParseSuccessResponse(normalized, statusCode, (int)sw.ElapsedMilliseconds, rawBody);
                }

                return MapProviderError(normalized, statusCode, (int)sw.ElapsedMilliseconds, rawBody);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                sw.Stop();
                _logger.LogWarning("GSTINAPI.in lookup timed out after {ElapsedMs}ms for GSTIN {MaskedGstin}.", sw.ElapsedMilliseconds, MaskGstin(normalized));
                return new GstinProviderLookupResponse
                {
                    IsSuccess = false,
                    HttpStatusCode = 504,
                    Gstin = normalized,
                    ResponseTimeMs = (int)sw.ElapsedMilliseconds,
                    ErrorCode = "PROVIDER_TIMEOUT",
                    ErrorMessage = "GST verification provider request timed out. Please try again."
                };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (HttpRequestException ex)
            {
                if (attempt < maxAttempts)
                {
                    var delayMs = attempt - 1 < _options.RetryDelaysMs.Length
                        ? _options.RetryDelaysMs[attempt - 1]
                        : _options.RetryDelaysMs.LastOrDefault(1000);
                    _logger.LogWarning(ex,
                        "GSTINAPI.in HTTP transport error on attempt {Attempt}/{MaxAttempts} for GSTIN {MaskedGstin}. Retrying in {DelayMs}ms.",
                        attempt, maxAttempts, MaskGstin(normalized), delayMs);

                    if (delayMs > 0)
                    {
                        await Task.Delay(delayMs, cancellationToken);
                    }
                    continue;
                }

                sw.Stop();
                _logger.LogWarning(ex, "GSTINAPI.in HTTP transport error for GSTIN {MaskedGstin}.", MaskGstin(normalized));
                return new GstinProviderLookupResponse
                {
                    IsSuccess = false,
                    HttpStatusCode = 502,
                    Gstin = normalized,
                    ResponseTimeMs = (int)sw.ElapsedMilliseconds,
                    ErrorCode = "PROVIDER_UNAVAILABLE",
                    ErrorMessage = "GST verification provider is temporarily unreachable."
                };
            }
            catch (JsonException ex)
            {
                sw.Stop();
                _logger.LogError(ex, "GSTINAPI.in returned invalid JSON for GSTIN {MaskedGstin}.", MaskGstin(normalized));
                return new GstinProviderLookupResponse
                {
                    IsSuccess = false,
                    HttpStatusCode = 502,
                    Gstin = normalized,
                    ResponseTimeMs = (int)sw.ElapsedMilliseconds,
                    ErrorCode = "INVALID_PROVIDER_RESPONSE",
                    ErrorMessage = "Received an invalid response format from the GST verification provider."
                };
            }
        }

        sw.Stop();
        return new GstinProviderLookupResponse
        {
            IsSuccess = false,
            HttpStatusCode = 502,
            Gstin = normalized,
            ResponseTimeMs = (int)sw.ElapsedMilliseconds,
            ErrorCode = "PROVIDER_UNAVAILABLE",
            ErrorMessage = "GST verification provider unavailable after retry attempts."
        };
    }

    public async Task<GstinApiUsageStatsDto?> GetUsageStatsAsync(CancellationToken cancellationToken = default)
    {
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new GstinApiUsageStatsDto
            {
                Available = false,
                Note = "GSTIN API key is not configured."
            };
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/v1/stats");
            request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
            request.Headers.TryAddWithoutValidation("Accept", "application/json");
            if (!request.Headers.Contains("User-Agent"))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", "AdityaPOS-ERP/1.0");
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new GstinApiUsageStatsDto
                {
                    Available = false,
                    FetchedAt = DateTime.UtcNow,
                    Note = $"Usage stats endpoint returned HTTP {(int)response.StatusCode}."
                };
            }

            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;
            var payload = root.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object
                ? dataEl
                : root;

            return new GstinApiUsageStatsDto
            {
                Available = true,
                TotalCalls = TryGetInt(payload, "total_calls", "totalCalls", "total"),
                SuccessCalls = TryGetInt(payload, "success_calls", "successCalls", "successful"),
                ErrorCalls = TryGetInt(payload, "error_calls", "errorCalls", "failed"),
                CreditsUsed = TryGetInt(payload, "credits_used", "creditsUsed"),
                FetchedAt = DateTime.UtcNow,
                Note = "Usage statistics do not represent a live wallet balance."
            };
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
        {
            return new GstinApiUsageStatsDto
            {
                Available = false,
                FetchedAt = DateTime.UtcNow,
                Note = "Usage stats currently unavailable."
            };
        }
    }

    private static GstinProviderLookupResponse ParseSuccessResponse(
        string normalizedGstin,
        int statusCode,
        int responseTimeMs,
        string rawBody)
    {
        using var doc = JsonDocument.Parse(rawBody);
        var root = doc.RootElement;

        var dataEl = root;
        if (root.TryGetProperty("data", out var nestedData) && nestedData.ValueKind == JsonValueKind.Object)
        {
            dataEl = nestedData;
        }
        else if (root.TryGetProperty("result", out var nestedResult) && nestedResult.ValueKind == JsonValueKind.Object)
        {
            dataEl = nestedResult;
        }

        // Handle APIs that wrap an error inside HTTP 200 payload
        if (TryGetBool(root, "error") == true || TryGetBool(root, "success") == false)
        {
            var errMsg = TryGetString(root, "message", "error_message", "error") ?? "GSTIN verification failed.";
            return new GstinProviderLookupResponse
            {
                IsSuccess = false,
                HttpStatusCode = statusCode,
                Gstin = normalizedGstin,
                ResponseTimeMs = responseTimeMs,
                ErrorCode = "PROVIDER_ERROR",
                ErrorMessage = errMsg
            };
        }

        var legalName = TryGetString(dataEl, "lgnm", "legal_name", "legalName");
        var tradeName = TryGetString(dataEl, "tradeNam", "trade_name", "tradeName");
        var regStatus = TryGetString(dataEl, "sts", "status", "registration_status", "registrationStatus");
        var taxpayerType = TryGetString(dataEl, "dty", "ctb", "taxpayer_type", "taxpayerType");
        var regDate = ParseFlexibleDate(TryGetString(dataEl, "rgdt", "registration_date", "registrationDate"));
        var cancelDate = ParseFlexibleDate(TryGetString(dataEl, "cxdt", "cancellation_date", "cancellationDate"));
        var creditsRemaining = TryGetInt(root, "credits_remaining", "creditsRemaining")
            ?? TryGetInt(dataEl, "credits_remaining", "creditsRemaining");

        GstinStructuredAddressDto? structuredAddress = null;
        string? formattedAddress = TryGetString(dataEl, "registered_address", "registeredAddress", "address");

        if (dataEl.TryGetProperty("pradr", out var pradr) && pradr.ValueKind == JsonValueKind.Object)
        {
            formattedAddress ??= TryGetString(pradr, "adr", "address", "fullAddress");
            if (pradr.TryGetProperty("addr", out var addrEl) && addrEl.ValueKind == JsonValueKind.Object)
            {
                structuredAddress = ParseStructuredAddress(addrEl);
            }
        }
        else if (dataEl.TryGetProperty("address_details", out var adEl) && adEl.ValueKind == JsonValueKind.Object)
        {
            structuredAddress = ParseStructuredAddress(adEl);
        }
        else if (dataEl.TryGetProperty("structured_address", out var saEl) && saEl.ValueKind == JsonValueKind.Object)
        {
            structuredAddress = ParseStructuredAddress(saEl);
        }

        if (structuredAddress != null)
        {
            structuredAddress.City ??= TryGetString(dataEl, "city");
            structuredAddress.Pincode ??= TryGetString(dataEl, "pincode", "pin");
        }

        if (string.IsNullOrWhiteSpace(formattedAddress) && structuredAddress != null)
        {
            formattedAddress = string.Join(", ", new[]
            {
                structuredAddress.BuildingNumber,
                structuredAddress.BuildingName,
                structuredAddress.Street,
                structuredAddress.Locality,
                structuredAddress.City,
                structuredAddress.District,
                structuredAddress.State,
                structuredAddress.Pincode
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        return new GstinProviderLookupResponse
        {
            IsSuccess = true,
            HttpStatusCode = statusCode,
            Gstin = TryGetString(dataEl, "gstin") ?? normalizedGstin,
            LegalName = legalName,
            TradeName = tradeName,
            RegistrationStatus = regStatus ?? "Active",
            TaxpayerType = taxpayerType,
            RegistrationDate = regDate,
            CancellationDate = cancelDate,
            RegisteredAddress = formattedAddress,
            StructuredAddress = structuredAddress,
            CreditsRemaining = creditsRemaining,
            ResponseTimeMs = responseTimeMs
        };
    }

    private static GstinStructuredAddressDto ParseStructuredAddress(JsonElement addrEl) => new()
    {
        BuildingNumber = TryGetString(addrEl, "bno", "buildingNumber", "building_number"),
        BuildingName = TryGetString(addrEl, "bnm", "buildingName", "building_name"),
        Floor = TryGetString(addrEl, "flno", "floor"),
        Street = TryGetString(addrEl, "st", "street"),
        Locality = TryGetString(addrEl, "loc", "locality"),
        District = TryGetString(addrEl, "dst", "district"),
        City = TryGetString(addrEl, "city", "loc", "locality"),
        State = TryGetString(addrEl, "stcd", "state", "stateName"),
        Landmark = TryGetString(addrEl, "landMark", "landmark"),
        Pincode = TryGetString(addrEl, "pncd", "pincode", "pin")
    };

    private static GstinProviderLookupResponse MapProviderError(
        string normalizedGstin,
        int statusCode,
        int responseTimeMs,
        string rawBody)
    {
        var apiMsg = TryExtractMessage(rawBody);
        var (errorCode, friendlyMsg) = statusCode switch
        {
            400 => ("INVALID_GSTIN_FORMAT", "Invalid GSTIN format."),
            401 => ("INVALID_API_KEY", "Invalid or missing GSTIN API key."),
            402 => ("INSUFFICIENT_CREDITS", "Insufficient GSTIN API credits. Please recharge your GSTINAPI account."),
            403 => ("ACCOUNT_DEACTIVATED", "GSTIN API account is deactivated or access is forbidden."),
            404 => ("GSTIN_NOT_FOUND", "GSTIN is not registered or no matching record was found."),
            429 => ("RATE_LIMIT_EXCEEDED", "GSTIN provider rate limit exceeded. Please try again later."),
            502 or 503 => ("PROVIDER_UNAVAILABLE", "GST verification provider is temporarily unavailable."),
            _ => ("VERIFICATION_FAILED", string.IsNullOrWhiteSpace(apiMsg) ? $"GST verification failed (HTTP {statusCode})." : apiMsg!)
        };

        return new GstinProviderLookupResponse
        {
            IsSuccess = false,
            HttpStatusCode = statusCode,
            Gstin = normalizedGstin,
            ResponseTimeMs = responseTimeMs,
            ErrorCode = errorCode,
            ErrorMessage = friendlyMsg
        };
    }

    private static string? TryExtractMessage(string rawBody)
    {
        if (string.IsNullOrWhiteSpace(rawBody)) return null;
        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            return TryGetString(doc.RootElement, "message", "error", "detail");
        }
        catch
        {
            return null;
        }
    }

    private static string? TryGetString(JsonElement el, params string[] names)
    {
        foreach (var name in names)
        {
            if (el.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                var val = prop.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(val)) return val;
            }
        }
        return null;
    }

    private static int? TryGetInt(JsonElement el, params string[] names)
    {
        foreach (var name in names)
        {
            if (el.TryGetProperty(name, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var i))
                    return i;
                if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var parsed))
                    return parsed;
            }
        }
        return null;
    }

    private static bool? TryGetBool(JsonElement el, params string[] names)
    {
        foreach (var name in names)
        {
            if (el.TryGetProperty(name, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.True) return true;
                if (prop.ValueKind == JsonValueKind.False) return false;
            }
        }
        return null;
    }

    private static DateTime? ParseFlexibleDate(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var formats = new[] { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "MM/dd/yyyy" };
        if (DateTime.TryParseExact(input.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var exact))
        {
            return exact;
        }
        if (DateTime.TryParse(input.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            return parsed;
        }
        return null;
    }

    private static int StatusCodes400() => (int)HttpStatusCode.BadRequest;

    private static string MaskGstin(string gstin) =>
        gstin.Length >= 6 ? $"{gstin[..2]}*****{gstin[^4..]}" : "***";
}
