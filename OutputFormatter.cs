namespace IpkL4Scan;

internal static class OutputFormatter
{
    public static string FormatScanResultLine(ScanResult result)
    {
        return result.IpAddress + " " + result.Port + " " + result.Protocol + " " + result.State;
    }
}
