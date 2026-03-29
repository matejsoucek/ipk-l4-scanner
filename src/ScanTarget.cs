using System.Net;

namespace IpkL4Scan;

internal class ScanTarget
{
    public ScanTarget(IPAddress sourceAddress, IPAddress destinationAddress, int port, string protocol)
    {
        SourceAddress = sourceAddress;
        DestinationAddress = destinationAddress;
        Port = port;
        Protocol = protocol;
    }

    public IPAddress SourceAddress { get; }
    public IPAddress DestinationAddress { get; }
    public int Port { get; }
    public string Protocol { get; }
}
