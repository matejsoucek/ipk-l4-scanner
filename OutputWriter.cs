namespace IpkL4Scan;

internal static class OutputWriter
{
    public static void WriteScanResults(List<ScanResult> results)
    {
        for (int i = 0; i < results.Count; i++)
        {
            string line = OutputFormatter.FormatScanResultLine(results[i]);
            Console.WriteLine(line);
        }
    }
}
