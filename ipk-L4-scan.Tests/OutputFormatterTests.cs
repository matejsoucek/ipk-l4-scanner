using System.Net;
using Xunit;

namespace IpkL4Scan.Tests;

public class OutputFormatterTests
{
    [Fact]
    public void FormatScanResultLine_ReturnsExpectedText()
    {
        ScanResult result = new ScanResult(
            IPAddress.Parse("127.0.0.1"),
            8080,
            ScanProtocol.Tcp,
            ScanState.Open);

        string line = OutputFormatter.FormatScanResultLine(result);

        Assert.Equal("127.0.0.1 8080 tcp open", line);
    }
}
