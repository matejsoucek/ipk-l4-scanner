using System.Net;
using Xunit;

namespace IpkL4Scan.Tests;

public class HostResolverTests
{
    [Fact]
    public void ResolveHost_Localhost_ReturnsAtLeastOneAddress()
    {
        HostResolveResult result = HostResolver.ResolveHost("localhost");

        Assert.True(result.IsValid);
        Assert.NotEmpty(result.IpAddresses);
    }

    [Fact]
    public void ResolveHost_InvalidHost_ReturnsError()
    {
        HostResolveResult result = HostResolver.ResolveHost("host-that-should-not-exist.invalid");

        Assert.False(result.IsValid);
        Assert.Equal("Nepovedlo se prevest host na ip", result.ErrorMessage);
    }

    [Fact]
    public void ResolveHost_LoopbackAddress_ReturnsLoopback()
    {
        HostResolveResult result = HostResolver.ResolveHost("127.0.0.1");

        Assert.True(result.IsValid);
        Assert.Contains(IPAddress.Parse("127.0.0.1"), result.IpAddresses);
    }
}
