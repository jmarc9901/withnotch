using WithNotch.Core.Net;

namespace WithNotch.Core.Tests;

public class LocalApiPolicyTests
{
    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("127.0.0.1:43110", true)]
    [InlineData("localhost", true)]
    [InlineData("LOCALHOST:43110", true)]
    [InlineData("[::1]", true)]
    [InlineData("[::1]:43110", true)]
    [InlineData("evil.example", false)]
    [InlineData("127.0.0.1.evil.example", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("[::1", false)]
    public void IsAllowedHost_OnlyAcceptsLoopbackNames(string host, bool expected)
    {
        Assert.Equal(expected, LocalApiPolicy.IsAllowedHost(host));
    }

    [Fact]
    public void IsAllowedHost_AllowsMissingHostHeader()
    {
        Assert.True(LocalApiPolicy.IsAllowedHost(null));
        Assert.True(LocalApiPolicy.IsAllowedHost("   "));
    }

    [Fact]
    public void IsBrowserRequest_DetectsOriginAndFetchMetadata()
    {
        Assert.False(LocalApiPolicy.IsBrowserRequest(null, null));
        Assert.False(LocalApiPolicy.IsBrowserRequest("  ", "   "));
        Assert.True(LocalApiPolicy.IsBrowserRequest("https://evil.example", null));
        Assert.True(LocalApiPolicy.IsBrowserRequest(null, "cross-site"));
        Assert.True(LocalApiPolicy.IsBrowserRequest("null", null));
    }

    [Fact]
    public void TokenMatches_WithoutConfiguredTokenAlwaysPasses()
    {
        Assert.True(LocalApiPolicy.TokenMatches(null, null));
        Assert.True(LocalApiPolicy.TokenMatches(string.Empty, "lo-que-sea"));
    }

    [Fact]
    public void TokenMatches_RequiresExactValue()
    {
        Assert.True(LocalApiPolicy.TokenMatches("secreto", "secreto"));
        Assert.False(LocalApiPolicy.TokenMatches("secreto", "secret0"));
        Assert.False(LocalApiPolicy.TokenMatches("secreto", null));
        Assert.False(LocalApiPolicy.TokenMatches("secreto", string.Empty));
        Assert.False(LocalApiPolicy.TokenMatches("secreto", "secreto-largo"));
    }

    [Fact]
    public void Clamp_TrimsShortensAndHandlesNull()
    {
        Assert.Equal(string.Empty, LocalApiPolicy.Clamp(null, 10));
        Assert.Equal(string.Empty, LocalApiPolicy.Clamp("   ", 10));
        Assert.Equal("hola", LocalApiPolicy.Clamp("  hola  ", 10));
        Assert.Equal("abcde", LocalApiPolicy.Clamp("abcdefgh", 5));
    }
}
