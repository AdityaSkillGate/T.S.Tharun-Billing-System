using AdityaPos.Api.Services;
using Xunit;

namespace AdityaPos.Tests;

public class RenderKeepAliveTests
{
    [Fact]
    public void ResolveTargetHealthUri_UsesRenderExternalUrl_AndAppendsHealth()
    {
        var uri = RenderKeepAliveOptions.ResolveTargetHealthUri(
            keepAliveUrl: null,
            renderExternalUrl: "https://aditya-pos-api.onrender.com/");

        Assert.NotNull(uri);
        Assert.Equal("https://aditya-pos-api.onrender.com/health", uri!.ToString());
    }

    [Fact]
    public void ResolveTargetHealthUri_PrefersExplicitKeepAliveUrl_AndAvoidsDuplicateHealthSuffix()
    {
        var uri = RenderKeepAliveOptions.ResolveTargetHealthUri(
            keepAliveUrl: "https://custom-api.example.com/health",
            renderExternalUrl: "https://aditya-pos-api.onrender.com");

        Assert.NotNull(uri);
        Assert.Equal("https://custom-api.example.com/health", uri!.ToString());
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("", "", null)]
    [InlineData("not-a-valid-url", null, null)]
    [InlineData("ftp://example.com", null, null)]
    [InlineData(null, "https://aditya-pos-api.onrender.com", "false")]
    [InlineData("https://aditya-pos-api.onrender.com", null, "0")]
    public void ResolveTargetHealthUri_ReturnsNull_WhenUnconfiguredInvalidOrDisabled(
        string? keepAliveUrl,
        string? renderExternalUrl,
        string? enabled)
    {
        var uri = RenderKeepAliveOptions.ResolveTargetHealthUri(
            keepAliveUrl,
            renderExternalUrl,
            enabled);

        Assert.Null(uri);
    }

    [Theory]
    [InlineData(null, 11)]
    [InlineData("", 11)]
    [InlineData("abc", 11)]
    [InlineData("2", 5)]
    [InlineData("10", 10)]
    [InlineData("12", 12)]
    [InlineData("13", 13)]
    [InlineData("20", 14)]
    public void ResolveIntervalMinutes_ClampsWithinSafeRenderWindow(string? raw, int expected)
    {
        var actual = RenderKeepAliveOptions.ResolveIntervalMinutes(raw);

        Assert.Equal(expected, actual);
    }
}
