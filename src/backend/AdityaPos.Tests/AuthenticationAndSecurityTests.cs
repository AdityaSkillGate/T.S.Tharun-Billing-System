using AdityaPos.Core.Entities.Identity;
using AdityaPos.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AdityaPos.Tests;

public class AuthenticationAndSecurityTests
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthenticationAndSecurityTests()
    {
        _passwordHasher = new PasswordHasher();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Jwt:Key", "AdityaPosMasterSuperSecretKeyForJwtAuthentication2026!MustBe32BytesOrLonger" },
                { "Jwt:Issuer", "AdityaPosApi" },
                { "Jwt:Audience", "AdityaPosClient" },
                { "Jwt:ExpiryMinutes", "60" }
            })
            .Build();

        _jwtTokenService = new JwtTokenService(configuration);
    }

    [Fact]
    public void PasswordHasher_ShouldHashAndVerifyCorrectly()
    {
        var password = "TharunOwner@123";
        var hash = _passwordHasher.HashPassword(password);

        Assert.NotEmpty(hash);
        Assert.NotEqual(password, hash);
        Assert.True(_passwordHasher.VerifyPassword(password, hash));
        Assert.False(_passwordHasher.VerifyPassword("WrongPassword", hash));
    }

    [Fact]
    public void JwtTokenService_ShouldGenerateValidAccessTokenWithClaims()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Username = "tharunadmin",
            Email = "owner@tharunpaints.com",
            FullName = "TS Tharun Paints Owner",
            IsSuperAdmin = false
        };

        var roles = new[] { "Tenant Owner" };
        var permissions = new[] { "pos.billing", "inventory.manage" };
        var branchId = Guid.NewGuid();

        var (token, expiresAt) = _jwtTokenService.GenerateAccessToken(user, roles, permissions, branchId);

        Assert.NotEmpty(token);
        Assert.True(expiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void JwtTokenService_ShouldGenerateSecureRefreshToken()
    {
        var userId = Guid.NewGuid();
        var refreshToken = _jwtTokenService.GenerateRefreshToken(userId, "127.0.0.1");

        Assert.NotNull(refreshToken);
        Assert.Equal(userId, refreshToken.UserId);
        Assert.NotEmpty(refreshToken.Token);
        Assert.True(refreshToken.IsActive);
        Assert.False(refreshToken.IsExpired);
        Assert.False(refreshToken.IsRevoked);
    }
}
