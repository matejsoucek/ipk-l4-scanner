using Xunit;
namespace IpkL4Scan.Tests;

public class ArgumentParserTests
{
    [Fact]
    public void Parse_ValidTcpAndUdpPorts_ReturnsParsedArguments()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "-t", "80,443",
            "-u", "53",
            "-w", "2000",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.True(result.IsValid);
        Assert.Equal("lo", result.Arguments.InterfaceName);
        Assert.Equal("localhost", result.Arguments.Host);
        Assert.Equal(2000, result.Arguments.TimeoutMs);
        Assert.Equal(new List<int> { 80, 443 }, result.Arguments.TcpPorts);
        Assert.Equal(new List<int> { 53 }, result.Arguments.UdpPorts);
    }

    [Fact]
    public void Parse_PortRange_ReturnsAllPortsInRange()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "-t", "20-23",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.True(result.IsValid);
        Assert.Equal(new List<int> { 20, 21, 22, 23 }, result.Arguments.TcpPorts);
    }

    [Fact]
    public void Parse_MissingInterface_ReturnsError()
    {
        string[] args = new[]
        {
            "-t", "80",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.False(result.IsValid);
        Assert.Equal("chyba: chybi povinne -i", result.ErrorMessage);
    }

    [Fact]
    public void Parse_UnknownArgument_ReturnsError()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "--bad",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.False(result.IsValid);
        Assert.Equal("chyba: neznamy argument --bad", result.ErrorMessage);
    }

    [Fact]
    public void Parse_DuplicatePorts_RemovesDuplicates()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "-t", "80,80,443",
            "-u", "53,53",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.True(result.IsValid);
        Assert.Equal(new List<int> { 80, 443 }, result.Arguments.TcpPorts);
        Assert.Equal(new List<int> { 53 }, result.Arguments.UdpPorts);
    }

    [Fact]
    public void Parse_InvalidPortRange_ReturnsError()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "-t", "30-20",
            "localhost"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.False(result.IsValid);
        Assert.Equal("chyba: spatny format tcp portu", result.ErrorMessage);
    }

    [Fact]
    public void Parse_DuplicateHost_ReturnsError()
    {
        string[] args = new[]
        {
            "-i", "lo",
            "-t", "80",
            "localhost",
            "example.com"
        };

        ParseResult result = ArgumentParser.Parse(args);

        Assert.False(result.IsValid);
        Assert.Equal("chyba: host muze byt jen jeden", result.ErrorMessage);
    }
}
