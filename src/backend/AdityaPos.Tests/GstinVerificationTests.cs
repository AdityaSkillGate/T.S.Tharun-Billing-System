using System.Net;
using System.Text;
using AdityaPos.Api.Controllers;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class GstinVerificationTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> _responder;
        public int CallCount { get; private set; }
        public List<string?> SeenApiKeys { get; } = new();
        public List<Uri?> RequestedUris { get; } = new();

        public StubHttpMessageHandler(Func<HttpRequestMessage, int, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            RequestedUris.Add(request.RequestUri);
            SeenApiKeys.Add(request.Headers.TryGetValues("x-api-key", out var vals) ? vals.FirstOrDefault() : null);
            return _responder(request, CallCount, cancellationToken);
        }
    }

    private static AppDbContext CreateDbContext(MockTenantService tenantService, string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options, tenantService);
    }

    private sealed class TestFixture
    {
        public Guid TenantId { get; } = Guid.NewGuid();
        public Guid CompanyAId { get; } = Guid.NewGuid();
        public Guid CompanyBId { get; } = Guid.NewGuid();
        public Guid BranchAId { get; } = Guid.NewGuid();
        public Guid BranchBId { get; } = Guid.NewGuid();
        public Guid OwnerUserId { get; } = Guid.NewGuid();
        public Guid CashierAUserId { get; } = Guid.NewGuid();
        public Guid CashierBUserId { get; } = Guid.NewGuid();
        public MockTenantService TenantService { get; }
        public AppDbContext Context { get; }

        public TestFixture(string dbName)
        {
            TenantService = new MockTenantService { TenantId = TenantId };
            Context = CreateDbContext(TenantService, dbName);
            Seed();
        }

        private void Seed()
        {
            var tenant = new Tenant { Id = TenantId, Name = "Tharun & UniTech", Code = "TST" };
            var compA = new Company { Id = CompanyAId, TenantId = TenantId, LegalName = "T.S. Tharun Paints", TradeName = "T.S. Tharun Paints", GSTIN = "33EXLPS0720R1ZW", State = "Tamil Nadu", StateCode = "33" };
            var compB = new Company { Id = CompanyBId, TenantId = TenantId, LegalName = "UniTech Construction Chemicals", TradeName = "UniTech Construction Chemicals", GSTIN = "33EXLPS0720R2ZV", State = "Tamil Nadu", StateCode = "33" };
            var branchA = new Branch { Id = BranchAId, TenantId = TenantId, CompanyId = CompanyAId, BranchCode = "TSTP-SKL", Name = "Sankarankovil" };
            var branchB = new Branch { Id = BranchBId, TenantId = TenantId, CompanyId = CompanyBId, BranchCode = "UT-MDU", Name = "Madurai" };

            var ownerRole = new Role { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Tenant Owner" };
            var cashierRole = new Role { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Cashier" };

            var owner = new User { Id = OwnerUserId, TenantId = TenantId, Username = "owner", Email = "owner@test.in", FullName = "Proprietor" };
            var cashierA = new User { Id = CashierAUserId, TenantId = TenantId, Username = "cashierA", Email = "ca@test.in", FullName = "Tharun Cashier" };
            var cashierB = new User { Id = CashierBUserId, TenantId = TenantId, Username = "cashierB", Email = "cb@test.in", FullName = "UniTech Cashier" };

            Context.Tenants.Add(tenant);
            Context.Companies.AddRange(compA, compB);
            Context.Branches.AddRange(branchA, branchB);
            Context.Roles.AddRange(ownerRole, cashierRole);
            Context.Users.AddRange(owner, cashierA, cashierB);
            Context.UserRoles.AddRange(
                new UserRole { UserId = OwnerUserId, RoleId = ownerRole.Id },
                new UserRole { UserId = CashierAUserId, RoleId = cashierRole.Id },
                new UserRole { UserId = CashierBUserId, RoleId = cashierRole.Id }
            );
            Context.UserBranchAccesses.AddRange(
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchAId, IsDefault = true },
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchBId },
                new UserBranchAccess { UserId = CashierAUserId, BranchId = BranchAId, IsDefault = true },
                new UserBranchAccess { UserId = CashierBUserId, BranchId = BranchBId, IsDefault = true }
            );
            Context.SaveChanges();
        }

        public GstinVerificationService CreateService(StubHttpMessageHandler handler, string? apiKey = "test-secret-rotated-key")
        {
            var dict = new Dictionary<string, string?>();
            if (apiKey != null) dict["GSTIN_API_KEY"] = apiKey;

            var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
            var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://www.gstinapi.in") };
            var options = new GstinApiOptions { RetryDelaysMs = new[] { 1, 1 } };
            var apiClient = new GstinApiClient(httpClient, config, NullLogger<GstinApiClient>.Instance, options);
            var auth = new CompanyBranchAuthorizationService(Context, TenantService);
            var cache = new MemoryCache(new MemoryCacheOptions());
            return new GstinVerificationService(Context, TenantService, auth, apiClient, cache, NullLogger<GstinVerificationService>.Instance);
        }
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    // Case 1: Valid Active GSTIN
    [Fact]
    public async Task Case01_ValidActiveGstin_ReturnsNormalizedData_UpdatesCreditsAndLogsHistory()
    {
        var fx = new TestFixture(nameof(Case01_ValidActiveGstin_ReturnsNormalizedData_UpdatesCreditsAndLogsHistory));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        {
          "gstin": "33EXLPS0720R1ZW",
          "lgnm": "THARUN PAINTS PROPRIETOR",
          "tradeNam": "T.S. THARUN PAINTS",
          "sts": "Active",
          "dty": "Regular",
          "rgdt": "01/07/2017",
          "credits_remaining": 48,
          "pradr": {
            "adr": "823/3 Thiruvenkadam Road, Sankarankovil, Tenkasi, Tamil Nadu 627756",
            "addr": { "bno": "823/3", "st": "Thiruvenkadam Road", "loc": "Sankarankovil", "dst": "Tenkasi", "stcd": "Tamil Nadu", "pncd": "627756" }
          }
        }
        """)));

        var svc = fx.CreateService(handler, "demo-secret-key-not-logged");
        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33exlps0720r1zw", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.True(res.IsSuccess);
        Assert.Equal(GstinVerificationStatus.VerifiedActive, res.VerificationStatus);
        Assert.Equal("Verified – Active", res.VerificationStatusLabel);
        Assert.Equal("THARUN PAINTS PROPRIETOR", res.LegalName);
        Assert.Equal("T.S. THARUN PAINTS", res.TradeName);
        Assert.Equal(48, res.CreditsRemaining);
        Assert.Equal("Regular", res.TaxpayerType);
        Assert.Equal("627756", res.StructuredAddress?.Pincode);
        Assert.Equal("demo-secret-key-not-logged", handler.SeenApiKeys.Single());

        var diag = await svc.GetIntegrationDiagnosticsAsync(fx.OwnerUserId);
        Assert.True(diag.IsConfigured);
        Assert.Equal(48, diag.LastKnownCreditsRemaining);
        Assert.Equal(1, diag.TotalSuccessfulLookups);

        // Secret never stored in AuditLogs or History
        var auditJson = await fx.Context.AuditLogs.Select(a => a.NewValuesJson).FirstOrDefaultAsync();
        Assert.DoesNotContain("demo-secret-key-not-logged", auditJson ?? string.Empty);
    }

    // Case 2: Invalid GSTIN format -> rejected without external HTTP call
    [Fact]
    public async Task Case02_InvalidGstinFormat_DoesNotCallExternalApi()
    {
        var fx = new TestFixture(nameof(Case02_InvalidGstinFormat_DoesNotCallExternalApi));
        var handler = new StubHttpMessageHandler((_, _, _) => throw new InvalidOperationException("Must not invoke HTTP!"));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "INVALID-123", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(400, res.HttpStatusCode);
        Assert.Equal("INVALID_GSTIN_FORMAT", res.ErrorCode);
        Assert.Equal(GstinVerificationStatus.VerificationFailed, res.VerificationStatus);
        Assert.Equal(0, handler.CallCount);
    }

    // Case 3: Nonexistent GSTIN (404)
    [Fact]
    public async Task Case03_NonexistentGstin_ReturnsNotFound_NoRetry()
    {
        var fx = new TestFixture(nameof(Case03_NonexistentGstin_ReturnsNotFound_NoRetry));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.NotFound, """{"message":"Not found"}""")));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33AAAAA0000A1Z5", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(404, res.HttpStatusCode);
        Assert.Equal(GstinVerificationStatus.NotFound, res.VerificationStatus);
        Assert.Equal("Not Found", res.VerificationStatusLabel);
        Assert.Equal(1, handler.CallCount);
    }

    // Case 4: Cancelled GSTIN
    [Fact]
    public async Task Case04_CancelledGstin_ReturnsVerifiedCancelledStatus()
    {
        var fx = new TestFixture(nameof(Case04_CancelledGstin_ReturnsVerifiedCancelledStatus));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        { "gstin": "33BBBBB1111B1Z2", "lgnm": "OLD TRADERS", "sts": "Cancelled", "cxdt": "15/03/2025", "credits_remaining": 40 }
        """)));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33BBBBB1111B1Z2", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.True(res.IsSuccess);
        Assert.Equal(GstinVerificationStatus.VerifiedCancelled, res.VerificationStatus);
        Assert.Equal("Verified – Cancelled", res.VerificationStatusLabel);
        Assert.NotNull(res.CancellationDate);
    }

    // Case 5: Suspended GSTIN
    [Fact]
    public async Task Case05_SuspendedGstin_ReturnsVerifiedSuspendedStatus()
    {
        var fx = new TestFixture(nameof(Case05_SuspendedGstin_ReturnsVerifiedSuspendedStatus));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        { "gstin": "33CCCCC2222C1Z3", "lgnm": "SUSPENDED CO", "sts": "Suspended", "credits_remaining": 39 }
        """)));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33CCCCC2222C1Z3", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.True(res.IsSuccess);
        Assert.Equal(GstinVerificationStatus.VerifiedSuspended, res.VerificationStatus);
        Assert.Equal("Verified – Suspended", res.VerificationStatusLabel);
    }

    // Case 6: API key invalid (401 -> no retry)
    [Fact]
    public async Task Case06_InvalidApiKey_Returns401Failed_WithoutRetry()
    {
        var fx = new TestFixture(nameof(Case06_InvalidApiKey_Returns401Failed_WithoutRetry));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.Unauthorized, """{"message":"Unauthorized"}""")));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(401, res.HttpStatusCode);
        Assert.Equal("INVALID_API_KEY", res.ErrorCode);
        Assert.Equal(GstinVerificationStatus.VerificationFailed, res.VerificationStatus);
        Assert.Equal(1, handler.CallCount);
    }

    // Case 7: API credits exhausted (402 -> out of credits alert, no retry)
    [Fact]
    public async Task Case07_CreditsExhausted402_SetsOutOfCreditsWarning_WithoutRetry()
    {
        var fx = new TestFixture(nameof(Case07_CreditsExhausted402_SetsOutOfCreditsWarning_WithoutRetry));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse((HttpStatusCode)402, """{"message":"Insufficient credits"}""")));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(402, res.HttpStatusCode);
        Assert.Equal("INSUFFICIENT_CREDITS", res.ErrorCode);
        Assert.Equal(1, handler.CallCount);

        var diag = await svc.GetIntegrationDiagnosticsAsync(fx.OwnerUserId);
        Assert.True(diag.IsOutOfCredits);
        Assert.True(diag.IsCriticalCreditWarning);
        Assert.Equal(0, diag.LastKnownCreditsRemaining);
    }

    // Case 8: API rate limit exceeded (429 -> retries up to 3 attempts)
    [Fact]
    public async Task Case08_RateLimitExceeded429_RetriesMax3Times()
    {
        var fx = new TestFixture(nameof(Case08_RateLimitExceeded429_RetriesMax3Times));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse((HttpStatusCode)429, """{"message":"Rate limit"}""")));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(429, res.HttpStatusCode);
        Assert.Equal("RATE_LIMIT_EXCEEDED", res.ErrorCode);
        Assert.Equal(3, handler.CallCount);
    }

    // Case 9: Provider timeout -> returns 504 safely
    [Fact]
    public async Task Case09_ProviderTimeout_Returns504WithoutVerification()
    {
        var fx = new TestFixture(nameof(Case09_ProviderTimeout_Returns504WithoutVerification));
        var handler = new StubHttpMessageHandler((_, _, _) => throw new TaskCanceledException("Simulated HTTP timeout"));
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(res.IsSuccess);
        Assert.Equal(504, res.HttpStatusCode);
        Assert.Equal("PROVIDER_TIMEOUT", res.ErrorCode);
        Assert.Equal(GstinVerificationStatus.VerificationFailed, res.VerificationStatus);
    }

    // Case 10: Provider unavailable (502 -> retries max 3 times, fails safely)
    [Fact]
    public async Task Case10_ProviderUnavailable502_RetriesMax3Times()
    {
        var fx = new TestFixture(nameof(Case10_ProviderUnavailable502_RetriesMax3Times));
        var handler = new StubHttpMessageHandler((_, attempt, _) =>
        {
            if (attempt < 3)
                return Task.FromResult(JsonResponse(HttpStatusCode.BadGateway, "Bad Gateway"));
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"gstin":"33EXLPS0720R1ZW","lgnm":"RECOVERED ENT","sts":"Active","credits_remaining":19}"""));
        });
        var svc = fx.CreateService(handler);

        var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.True(res.IsSuccess);
        Assert.Equal(3, handler.CallCount);
        Assert.Equal(19, res.CreditsRemaining);

        // Credits = 19 triggers LowCreditWarning (default threshold 20)
        var diag = await svc.GetIntegrationDiagnosticsAsync(fx.OwnerUserId);
        Assert.True(diag.IsLowCreditWarning);
        Assert.False(diag.IsCriticalCreditWarning);
    }

    // Case 11: Repeated lookup of same GSTIN -> served from cache without burning extra credit
    [Fact]
    public async Task Case11_RepeatedLookupSameGstin_UsesCacheAndAvoidsDuplicateCall()
    {
        var fx = new TestFixture(nameof(Case11_RepeatedLookupSameGstin_UsesCacheAndAvoidsDuplicateCall));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        { "gstin": "33EXLPS0720R1ZW", "lgnm": "THARUN PAINTS", "sts": "Active", "credits_remaining": 30 }
        """)));
        var svc = fx.CreateService(handler);

        var first = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);
        var second = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);

        Assert.False(first.ServedFromCache);
        Assert.True(second.ServedFromCache);
        Assert.Equal(1, handler.CallCount);
    }

    // Case 12 & 13: Customer keeps manual Display Name + Legal/Trade Name + Separate Registered & Delivery Addresses
    [Fact]
    public async Task Case12And13_CustomerPreservesDisplayNameAndSeparateRegisteredBillingDeliveryAddresses()
    {
        var fx = new TestFixture(nameof(Case12And13_CustomerPreservesDisplayNameAndSeparateRegisteredBillingDeliveryAddresses));
        var repo = new CustomerRepository(fx.Context);
        var uow = new UnitOfWork(fx.Context);
        var custSvc = new CustomerService(repo, uow, fx.TenantService, fx.Context);

        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        { "gstin": "33EXLPS0720R2ZV", "lgnm": "UNITECH LEGAL ENTITY", "tradeNam": "UNITECH CHEMICALS", "sts": "Active", "credits_remaining": 55, "pradr": { "adr": "Madurai Principal Office Address" } }
        """)));
        var gstinSvc = fx.CreateService(handler);
        var verifyRes = await gstinSvc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R2ZV", CompanyId = fx.CompanyBId }, fx.OwnerUserId);

        var created = await custSvc.CreateCustomerAsync(new CreateCustomerRequest
        {
            CompanyId = fx.CompanyBId,
            Name = "Ramesh Builders (Site Account)", // Manual display name differs from Legal Name
            LegalName = verifyRes.LegalName,
            TradeName = verifyRes.TradeName,
            CustomerType = CustomerType.RegisteredB2B,
            Phone = "9842100099",
            GSTIN = "33EXLPS0720R2ZV",
            RegisteredAddress = verifyRes.RegisteredAddress,
            BillingAddress = "Head Office Billing Desk, Madurai",
            DeliveryAddress = "NH-44 Bypass Project Site, Tirunelveli",
            VerificationHistoryId = verifyRes.VerificationHistoryId
        });

        Assert.Equal("Ramesh Builders (Site Account)", created.Name);
        Assert.Equal("UNITECH LEGAL ENTITY", created.LegalName);
        Assert.Equal("UNITECH CHEMICALS", created.TradeName);
        Assert.Equal("Madurai Principal Office Address", created.RegisteredAddress);
        Assert.Equal("Head Office Billing Desk, Madurai", created.BillingAddress);
        Assert.Equal("NH-44 Bypass Project Site, Tirunelveli", created.DeliveryAddress);
        Assert.Equal(GstinVerificationStatus.VerifiedActive, created.VerificationStatus);
    }

    // Case 14: Cross-company isolation & Cashier admin diagnostics restriction
    [Fact]
    public async Task Case14_CompanyAUserCannotAccessCompanyBVerificationData_AndCashierBlockedFromDiagnostics()
    {
        var fx = new TestFixture(nameof(Case14_CompanyAUserCannotAccessCompanyBVerificationData_AndCashierBlockedFromDiagnostics));
        var handler = new StubHttpMessageHandler((_, _, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, """
        { "gstin": "33EXLPS0720R2ZV", "lgnm": "UNITECH ENTITY", "sts": "Active", "credits_remaining": 25 }
        """)));
        var svc = fx.CreateService(handler);

        // Cashier B verifies under Company B
        await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R2ZV", CompanyId = fx.CompanyBId }, fx.CashierBUserId);

        // Cashier A (Tharun Paints only) tries to access Company B verification history -> Unauthorized
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            svc.GetCompanyVerificationHistoryAsync(fx.CompanyBId, null, fx.CashierAUserId));

        // Cashier A tries to verify a GSTIN against Company B -> Unauthorized
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R2ZV", CompanyId = fx.CompanyBId }, fx.CashierAUserId));

        // Cashier A tries to view admin GSTIN credit diagnostics -> Unauthorized
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            svc.GetIntegrationDiagnosticsAsync(fx.CashierAUserId));
    }

    // Case 15: API key not configured
    [Fact]
    public async Task Case15_MissingApiKey_FailsSafelyWithoutCrashingOrExposingSecret()
    {
        var fx = new TestFixture(nameof(Case15_MissingApiKey_FailsSafelyWithoutCrashingOrExposingSecret));
        var prev = Environment.GetEnvironmentVariable("GSTIN_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GSTIN_API_KEY", null);
            var handler = new StubHttpMessageHandler((_, _, _) => throw new InvalidOperationException("Must not call HTTP without API key!"));
            var svc = fx.CreateService(handler, apiKey: null);

            var res = await svc.VerifyGstinAsync(new VerifyGstinRequest { Gstin = "33EXLPS0720R1ZW", CompanyId = fx.CompanyAId }, fx.OwnerUserId);
            Assert.False(res.IsSuccess);
            Assert.Equal(503, res.HttpStatusCode);
            Assert.Equal("API_KEY_NOT_CONFIGURED", res.ErrorCode);
            Assert.Equal(0, handler.CallCount);

            var diag = await svc.GetIntegrationDiagnosticsAsync(fx.OwnerUserId);
            Assert.False(diag.IsConfigured);
            Assert.Equal("Not Configured", diag.ConfigurationStatus);
        }
        finally
        {
            Environment.SetEnvironmentVariable("GSTIN_API_KEY", prev);
        }
    }
}
