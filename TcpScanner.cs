namespace IpkL4Scan;

internal static class TcpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs, SharpPcap.ICaptureDevice captureDevice)
    {
        _ = target;
        _ = timeoutMs;
        _ = captureDevice;

        return new List<ScanResult>();
    }
}
