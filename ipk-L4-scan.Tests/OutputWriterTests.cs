using System.Net;
using Xunit;

namespace IpkL4Scan.Tests;

public class OutputWriterTests
{
    [Fact]
    public void WriteScanResults_WritesEachResultOnItsOwnLine()
    {
        List<ScanResult> results = new List<ScanResult>
        {
            new ScanResult(IPAddress.Parse("127.0.0.1"), 22, ScanProtocol.Tcp, ScanState.Open),
            new ScanResult(IPAddress.Parse("127.0.0.1"), 53, ScanProtocol.Udp, ScanState.Closed)
        };

        StringWriter output = new StringWriter();
        TextWriter originalOutput = Console.Out;

        try
        {
            Console.SetOut(output);

            OutputWriter.WriteScanResults(results);
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        string expected =
            "127.0.0.1 22 tcp open" + Environment.NewLine +
            "127.0.0.1 53 udp closed" + Environment.NewLine;

        Assert.Equal(expected, output.ToString());
    }
}
