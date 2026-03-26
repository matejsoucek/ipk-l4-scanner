using System.Net;

namespace IpkL4Scan;

internal class CapturedPacketInfo
{
    public CapturedPacketInfo(
        IPAddress sourceAddress,
        IPAddress destinationAddress,
        int sourcePort,
        int destinationPort,
        string protocol,
        string state,
        DateTime receivedAt)
    {
        SourceAddress = sourceAddress;
        DestinationAddress = destinationAddress;
        SourcePort = sourcePort;
        DestinationPort = destinationPort;
        Protocol = protocol;
        State = state;
        ReceivedAt = receivedAt;
    }

    public IPAddress SourceAddress { get; }
    public IPAddress DestinationAddress { get; }
    public int SourcePort { get; }
    public int DestinationPort { get; }
    public string Protocol { get; }
    public string State { get; }
    public DateTime ReceivedAt { get; }
}
