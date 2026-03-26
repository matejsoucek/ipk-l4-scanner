namespace IpkL4Scan;

internal static class ScanExecutor
{
    public static List<ScanResult> Execute(List<ScanTarget> targets, int timeoutMs, SignalState signalState)
    {
        List<ScanResult> results = new List<ScanResult>();
        bool hasTcpTargets = HasTcpTargets(targets);

        if (!hasTcpTargets)
        {
            // kdyz se skenuje jen udp, neni potreba zbytecne otevirat capture session
            for (int i = 0; i < targets.Count; i++)
            {
                if (signalState.IsStopRequested)
                {
                    break;
                }

                ScanTarget target = targets[i];
                List<ScanResult> targetResults = ExecuteTargetWithoutCapture(target, timeoutMs);
                results.AddRange(targetResults);
            }

            return results;
        }

        string interfaceName = "";
        if (targets.Count > 0)
        {
            interfaceName = InterfaceService.GetInterfaceNameByAddress(targets[0].SourceAddress);
        }

        if (interfaceName == "")
        {
            return results;
        }

        // pro tcp nechavam jednu capture session pro cely scan, je to stabilnejsi
        using CaptureSession captureSession = new CaptureSession(interfaceName);

        for (int i = 0; i < targets.Count; i++)
        {
            if (signalState.IsStopRequested)
            {
                break;
            }

            ScanTarget target = targets[i];
            List<ScanResult> targetResults = ExecuteTarget(target, timeoutMs, captureSession);
            results.AddRange(targetResults);
        }

        return results;
    }

    private static bool HasTcpTargets(List<ScanTarget> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Protocol == ScanProtocol.Tcp)
            {
                return true;
            }
        }

        return false;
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

    private static List<ScanResult> ExecuteTargetWithoutCapture(ScanTarget target, int timeoutMs)
    {
        if (target.Protocol == ScanProtocol.Udp)
        {
            return UdpScanner.Scan(target, timeoutMs);
        }

        return new List<ScanResult>();
    }
}
