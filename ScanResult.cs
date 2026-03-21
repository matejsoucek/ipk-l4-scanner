using System.Net;

namespace IpkL4Scan;

internal class ScanResult
{
    public ScanResult(IPAddress ipAddress, int port, string protocol, string state)
    {
        IpAddress = ipAddress;
        Port = port;
        Protocol = protocol;
        State = state;
    }

    public IPAddress IpAddress { get; }
    public int Port { get; }
    public string Protocol { get; }
    public string State { get; }
}
