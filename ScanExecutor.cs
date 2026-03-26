namespace IpkL4Scan;

internal static class ScanExecutor
{
    public static List<ScanResult> Execute(List<ScanTarget> targets, int timeoutMs, SignalState signalState)
    {
        List<ScanResult> results = new List<ScanResult>();
        string interfaceName = "";

        if (targets.Count > 0)
        {
            interfaceName = InterfaceService.GetInterfaceNameByAddress(targets[0].SourceAddress);
        }

        if (interfaceName == "")
        {
            return results;
        }

        using CaptureSession captureSession = new CaptureSession(interfaceName);

        for (int i = 0; i < targets.Count; i++)
        {
            if (signalState.IsStopRequested)
            {
                break;
            }

            ScanTarget target = targets[i];
            List<ScanResult> targetResults = ExecuteTarget(target, timeoutMs, captureSession);

            for (int j = 0; j < targetResults.Count; j++)
            {
                results.Add(targetResults[j]);
            }
        }

        return results;
    }

    private static List<ScanResult> ExecuteTarget(ScanTarget target, int timeoutMs, CaptureSession captureSession)
    {
        if (target.Protocol == ScanProtocol.Tcp)
        {
            return TcpScanner.Scan(target, timeoutMs, captureSession);
        }

        if (target.Protocol == ScanProtocol.Udp)
        {
            return UdpScanner.Scan(target, timeoutMs);
        }

        return new List<ScanResult>();
    }
}
