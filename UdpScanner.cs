namespace IpkL4Scan;

internal static class UdpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs, SharpPcap.ICaptureDevice captureDevice)
    {
        _ = target;
        _ = timeoutMs;
        _ = captureDevice;

        return new List<ScanResult>();
    }
}
