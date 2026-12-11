using System.Net;
using System.Text.Json;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Api.Middleware;

public class CorrelationIdMiddleware
{
    private const string CorrelationIdHeaderName = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId;
        if (context.Request.Headers.TryGetValue(CorrelationIdHeaderName, out var headerVal) &&
            !string.IsNullOrWhiteSpace(headerVal.FirstOrDefault()))
        {
            correlationId = headerVal.First()!;
        }
        else if (context.Request.Headers.TryGetValue("X-Request-ID", out var reqVal) &&
                 !string.IsNullOrWhiteSpace(reqVal.FirstOrDefault()))
        {
            correlationId = reqVal.First()!;
        }
        else
        {
            correlationId = Guid.NewGuid().ToString("D");
        }

        context.Items["CorrelationId"] = correlationId;

        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(CorrelationIdHeaderName))
            {
                context.Response.Headers.Append(CorrelationIdHeaderName, correlationId);
            }
            return Task.CompletedTask;
        });

        using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await _next(context);
        }
    }
}

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentTenantService currentTenantService, AppDbContext dbContext)
    {
        Guid tenantIdFromHeader = Guid.Empty;
        bool hasHeader = context.Request.Headers.TryGetValue("X-Tenant-ID", out var headerValue) &&
                         Guid.TryParse(headerValue.FirstOrDefault(), out tenantIdFromHeader);

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var isSuperAdminClaim = context.User.FindFirst("is_super_admin")?.Value;
            bool isSuperAdmin = string.Equals(isSuperAdminClaim, "true", StringComparison.OrdinalIgnoreCase)
                                || context.User.IsInRole("Platform Super Admin");

            var tenantClaim = context.User.FindFirst("tenant_id")?.Value;
            Guid? claimTenantId = Guid.TryParse(tenantClaim, out var parsedClaim) ? parsedClaim : null;

            if (hasHeader)
            {
                if (isSuperAdmin)
                {
                    // Super Admin can switch tenant via X-Tenant-ID header.
                    // Validate that the target tenant exists and is active.
                    var tenant = await dbContext.Tenants.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(t => t.Id == tenantIdFromHeader);

                    if (tenant == null || !tenant.IsActive)
                    {
                        context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(JsonSerializer.Serialize(new
                        {
                            status = 403,
                            message = "The specified tenant does not exist or is inactive."
                        }));
                        return;
                    }

                    currentTenantService.SetTenantId(tenantIdFromHeader);
                }
                else
                {
                    // Non-superadmin user sent X-Tenant-ID header.
                    // Prevent tenant spoofing: reject cross-tenant access attempts.
                    if (claimTenantId.HasValue && tenantIdFromHeader != claimTenantId.Value)
                    {
                        context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(JsonSerializer.Serialize(new
                        {
                            status = 403,
                            message = "Access denied: unauthorized cross-tenant access attempt."
                        }));
                        return;
                    }

                    if (claimTenantId.HasValue)
                    {
                        currentTenantService.SetTenantId(claimTenantId.Value);
                    }
                }
            }
            else
            {
                // No X-Tenant-ID header provided: strictly enforce claim
                if (claimTenantId.HasValue)
                {
                    currentTenantService.SetTenantId(claimTenantId.Value);
                }
            }
        }
        else
        {
            // Unauthenticated request: ignore X-Tenant-ID header completely to prevent tenant spoofing
        }

        await _next(context);
    }
}

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("D");

            int statusCode;
            string message;
            string? detail;

            switch (ex)
            {
                case ArgumentException argEx:
                    statusCode = (int)HttpStatusCode.BadRequest;
                    message = argEx.Message;
                    detail = "Invalid argument provided.";
                    _logger.LogWarning(argEx, "Bad request argument. CorrelationId: {CorrelationId}, Message: {Message}", correlationId, argEx.Message);
                    break;

                case InvalidOperationException invEx:
                    statusCode = (int)HttpStatusCode.BadRequest;
                    message = invEx.Message;
                    detail = "Operation cannot be completed in current state.";
                    _logger.LogWarning(invEx, "Invalid business operation. CorrelationId: {CorrelationId}, Message: {Message}", correlationId, invEx.Message);
                    break;

                case KeyNotFoundException knfEx:
                    statusCode = (int)HttpStatusCode.NotFound;
                    message = knfEx.Message;
                    detail = "The requested resource was not found.";
                    _logger.LogWarning(knfEx, "Resource not found. CorrelationId: {CorrelationId}, Message: {Message}", correlationId, knfEx.Message);
                    break;

                case UnauthorizedAccessException unauthEx:
                    statusCode = (int)HttpStatusCode.Forbidden;
                    message = string.IsNullOrWhiteSpace(unauthEx.Message) ? "Access is denied." : unauthEx.Message;
                    detail = "Authorization failure.";
                    _logger.LogWarning(unauthEx, "Forbidden access. CorrelationId: {CorrelationId}, Message: {Message}", correlationId, unauthEx.Message);
                    break;

                default:
                    statusCode = (int)HttpStatusCode.InternalServerError;
                    message = "An unexpected error occurred. Please contact system support.";
                    detail = _env.IsDevelopment() ? ex.Message : "Internal server error. Refer to correlation ID for diagnostic investigation.";
                    _logger.LogError(ex, "Unhandled server error. CorrelationId: {CorrelationId}", correlationId);
                    break;
            }

            if (!context.Response.HasStarted)
            {
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = statusCode;

                var response = new
                {
                    status = statusCode,
                    message = message,
                    correlationId = correlationId,
                    detail = detail
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            }
        }
    }
}
