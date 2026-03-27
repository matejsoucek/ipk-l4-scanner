namespace IpkL4Scan;

internal static class ScanExecutor
{
    public static List<ScanResult> Execute(List<ScanTarget> targets, int timeoutMs, SignalState signalState)
    {
        List<ScanResult> results = new List<ScanResult>();

        for (int i = 0; i < targets.Count; i++)
        {
            if (signalState.IsStopRequested)
            {
                break;
            }

            ScanTarget target = targets[i];
            List<ScanResult> targetResults = ExecuteTarget(target, timeoutMs);
            results.AddRange(targetResults);
        }

        return results;
    }

    private static List<ScanResult> ExecuteTarget(ScanTarget target, int timeoutMs)
    {
        if (target.Protocol == ScanProtocol.Tcp)
        {
            return TcpScanner.Scan(target, timeoutMs);
        }

        if (target.Protocol == ScanProtocol.Udp)
        {
            return UdpScanner.Scan(target, timeoutMs);
        }

        return new List<ScanResult>();
    }
}
