using System.Net;

namespace IpkL4Scan;

internal class ScanTarget
{
    public ScanTarget(IPAddress ipAddress, int port, string protocol)
    {
        IpAddress = ipAddress;
        Port = port;
        Protocol = protocol;
    }

    public IPAddress IpAddress { get; }
    public int Port { get; }
    public string Protocol { get; }
}
