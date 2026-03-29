using System.Net;
using Xunit;

namespace IpkL4Scan.Tests;

public class ScanTargetBuilderTests
{
    [Fact]
    public void BuildTargets_WithIpv4AndIpv6Targets_UsesMatchingSourceAddresses()
    {
        InterfaceInfo interfaceInfo = new InterfaceInfo(
            "lo",
            new List<IPAddress> { IPAddress.Parse("127.0.0.1") },
            new List<IPAddress> { IPAddress.Parse("::1") });

        List<IPAddress> ipAddresses = new List<IPAddress>
        {
            IPAddress.Parse("127.0.0.1"),
            IPAddress.Parse("::1")
        };

        TargetBuildResult result = ScanTargetBuilder.BuildTargets(
            interfaceInfo,
            ipAddresses,
            new List<int> { 80 },
            new List<int> { 53 });

        Assert.True(result.IsValid);
        Assert.Equal(4, result.Targets.Count);
        Assert.Equal(IPAddress.Parse("127.0.0.1"), result.Targets[0].SourceAddress);
        Assert.Equal(IPAddress.Parse("127.0.0.1"), result.Targets[0].DestinationAddress);
        Assert.Equal(IPAddress.Parse("::1"), result.Targets[2].SourceAddress);
        Assert.Equal(IPAddress.Parse("::1"), result.Targets[2].DestinationAddress);
    }

    [Fact]
    public void BuildTargets_MissingIpv6SourceAddress_ReturnsError()
    {
        InterfaceInfo interfaceInfo = new InterfaceInfo(
            "lo",
            new List<IPAddress> { IPAddress.Parse("127.0.0.1") },
            new List<IPAddress>());

        List<IPAddress> ipAddresses = new List<IPAddress>
        {
            IPAddress.Parse("::1")
        };

        TargetBuildResult result = ScanTargetBuilder.BuildTargets(
            interfaceInfo,
            ipAddresses,
            new List<int> { 80 },
            new List<int>());

        Assert.False(result.IsValid);
        Assert.Equal("Rozhrani nema vhodnou lokalni adresu pro cil ::1", result.ErrorMessage);
    }

    [Fact]
    public void BuildTargets_WithTwoPortsForOneAddress_ReturnsCorrectTargetCount()
    {
        InterfaceInfo interfaceInfo = new InterfaceInfo(
            "lo",
            new List<IPAddress> { IPAddress.Parse("127.0.0.1") },
            new List<IPAddress>());

        List<IPAddress> ipAddresses = new List<IPAddress>
        {
            IPAddress.Parse("127.0.0.1")
        };

        TargetBuildResult result = ScanTargetBuilder.BuildTargets(
            interfaceInfo,
            ipAddresses,
            new List<int> { 22, 80 },
            new List<int> { 53 });

        Assert.True(result.IsValid);
        Assert.Equal(3, result.Targets.Count);
        Assert.Equal(22, result.Targets[0].Port);
        Assert.Equal(80, result.Targets[1].Port);
        Assert.Equal(53, result.Targets[2].Port);
    }
}
