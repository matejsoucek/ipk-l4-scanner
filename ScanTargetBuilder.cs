using System.Net;

namespace IpkL4Scan;

internal static class ScanTargetBuilder
{
    public static List<ScanTarget> BuildTargets(List<IPAddress> ipAddresses, List<int> tcpPorts, List<int> udpPorts)
    {
        List<ScanTarget> targets = new List<ScanTarget>();

        for (int i = 0; i < ipAddresses.Count; i++)
        {
            IPAddress ip = ipAddresses[i];

            for (int j = 0; j < tcpPorts.Count; j++)
            {
                targets.Add(new ScanTarget(ip, tcpPorts[j], "tcp"));
            }

            for (int j = 0; j < udpPorts.Count; j++)
            {
                targets.Add(new ScanTarget(ip, udpPorts[j], "udp"));
            }
        }

        return targets;
    }
}
