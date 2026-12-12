namespace AdityaPos.Api.Services;

/// <summary>
/// Configuration helpers for keeping a Render free-tier web service warm via external /health requests.
/// </summary>
public static class RenderKeepAliveOptions
{
    public const int DefaultIntervalMinutes = 11;
    public const int MinIntervalMinutes = 5;
    public const int MaxIntervalMinutes = 14;
    public const string HttpClientName = "RenderKeepAlive";

    /// <summary>
    /// Resolves the target /health URI from explicit KEEP_ALIVE_URL or Render's injected RENDER_EXTERNAL_URL.
    /// Returns null when disabled or when no external http/https URL is available.
    /// </summary>
    public static Uri? ResolveTargetHealthUri(
        string? keepAliveUrl,
        string? renderExternalUrl,
        string? keepAliveEnabled = null)
    {
        if (string.Equals(keepAliveEnabled?.Trim(), "false", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(keepAliveEnabled?.Trim(), "0", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rawUrl = !string.IsNullOrWhiteSpace(keepAliveUrl)
            ? keepAliveUrl.Trim()
            : renderExternalUrl?.Trim();

        if (string.IsNullOrWhiteSpace(rawUrl) ||
            !Uri.TryCreate(rawUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        var normalizedBase = rawUrl.TrimEnd('/');
        if (normalizedBase.EndsWith("/health", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(normalizedBase);
        }

        return new Uri($"{normalizedBase}/health");
    }

    /// <summary>
    /// Parses the keep-alive ping interval in minutes, defaulting to 11 minutes and clamping to [5, 14]
    /// so pings stay inside Render's 15-minute idle spin-down window.
    /// </summary>
    public static int ResolveIntervalMinutes(string? rawMinutes)
    {
        if (!int.TryParse(rawMinutes?.Trim(), out var parsed))
        {
            return DefaultIntervalMinutes;
        }

        return Math.Clamp(parsed, MinIntervalMinutes, MaxIntervalMinutes);
    }
}

/// <summary>
/// Background service that periodically pings the configured public /health URL (e.g. RENDER_EXTERNAL_URL)
/// to reduce idle sleep transitions when Render external URL is configured.
/// Does nothing in local development or tests where no external URL is set.
/// </summary>
public sealed class RenderKeepAliveService : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RenderKeepAliveService> _logger;

    public RenderKeepAliveService(
        IHttpClientFactory httpClientFactory,
        ILogger<RenderKeepAliveService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var targetUri = RenderKeepAliveOptions.ResolveTargetHealthUri(
            Environment.GetEnvironmentVariable("KEEP_ALIVE_URL"),
            Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL"),
            Environment.GetEnvironmentVariable("KEEP_ALIVE_ENABLED"));

        if (targetUri == null)
        {
            return;
        }

        var intervalMinutes = RenderKeepAliveOptions.ResolveIntervalMinutes(
            Environment.GetEnvironmentVariable("KEEP_ALIVE_INTERVAL_MINUTES"));

        _logger.LogInformation(
            "Render keep-alive timer active: pinging {TargetUri} every {IntervalMinutes} minute(s).",
            targetUri,
            intervalMinutes);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var client = _httpClientFactory.CreateClient(RenderKeepAliveOptions.HttpClientName);
                using var request = new HttpRequestMessage(HttpMethod.Get, targetUri);
                using var response = await client.SendAsync(request, stoppingToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Keep-alive ping to {TargetUri} returned HTTP {StatusCode}.",
                        targetUri,
                        (int)response.StatusCode);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Keep-alive ping to {TargetUri} failed.", targetUri);
            }
        }
    }
}
