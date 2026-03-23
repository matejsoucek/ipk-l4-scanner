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
            string interfaceName = InterfaceService.GetInterfaceNameByAddress(target.SourceAddress);
            if (interfaceName == "")
            {
                continue;
            }

            List<ScanResult> targetResults = ExecuteTarget(target, timeoutMs, interfaceName);

            for (int j = 0; j < targetResults.Count; j++)
            {
                results.Add(targetResults[j]);
            }
        }

        return results;
    }

    private static List<ScanResult> ExecuteTarget(ScanTarget target, int timeoutMs, string interfaceName)
    {
        if (target.Protocol == ScanProtocol.Tcp)
        {
            return TcpScanner.Scan(target, timeoutMs, interfaceName);
        }

        if (target.Protocol == ScanProtocol.Udp)
        {
            return UdpScanner.Scan(target, timeoutMs, interfaceName);
        }

        return new List<ScanResult>();
    }
}
