using System.Net;
using PacketDotNet;
using SharpPcap;

namespace IpkL4Scan;

internal class CaptureSession : IDisposable
{
    private readonly ICaptureDevice captureDevice;
    private readonly List<CapturedPacketInfo> packets;
    private readonly object packetsLock;

    public CaptureSession(string interfaceName)
    {
        captureDevice = CaptureDeviceService.OpenDevice(interfaceName);
        packets = new List<CapturedPacketInfo>();
        packetsLock = new object();

        // tady uz posloucham jen tcp, udp se nakonec resi jednoduseji primo v UdpScanner
        captureDevice.Filter = "tcp";
        captureDevice.OnPacketArrival += OnPacketArrival;
        captureDevice.StartCapture();
    }

    public void Dispose()
    {
        try
        {
            captureDevice.StopCapture();
        }
        catch
        {
        }

        captureDevice.OnPacketArrival -= OnPacketArrival;
        captureDevice.Close();
    }

    public string WaitForTcpState(ScanTarget target, int sourcePort, DateTime sentAt, int timeoutMs)
    {
        DateTime timeoutAt = sentAt.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow <= timeoutAt)
        {
            string state = FindTcpState(target, sourcePort, sentAt);
            if (state != "")
            {
                return state;
            }

            Thread.Sleep(10);
        }

        return "";
    }

    private void OnPacketArrival(object sender, PacketCapture packetCapture)
    {
        RawCapture rawCapture = packetCapture.GetPacket();
        Packet packet = Packet.ParsePacket(rawCapture.LinkLayerType, rawCapture.Data);

        IPv4Packet ipv4Packet = packet.Extract<IPv4Packet>();
        if (ipv4Packet != null)
        {
            HandleIpv4Packet(ipv4Packet);
            return;
        }

        IPv6Packet ipv6Packet = packet.Extract<IPv6Packet>();
        if (ipv6Packet != null)
        {
            HandleIpv6Packet(ipv6Packet);
        }
    }

    private void HandleIpv4Packet(IPv4Packet ipv4Packet)
    {
        TcpPacket tcpPacket = ipv4Packet.Extract<TcpPacket>();
        if (tcpPacket != null)
        {
            AddTcpPacket(ipv4Packet.SourceAddress, ipv4Packet.DestinationAddress, tcpPacket);
        }
    }

    private void HandleIpv6Packet(IPv6Packet ipv6Packet)
    {
        TcpPacket tcpPacket = ipv6Packet.Extract<TcpPacket>();
        if (tcpPacket != null)
        {
            AddTcpPacket(ipv6Packet.SourceAddress, ipv6Packet.DestinationAddress, tcpPacket);
        }
    }

    private void AddTcpPacket(IPAddress sourceAddress, IPAddress destinationAddress, TcpPacket tcpPacket)
    {
        if (tcpPacket.Bytes.Length <= 13)
        {
            return;
        }

        byte flags = tcpPacket.Bytes[13];

        bool synAck = (flags & 18) == 18;
        if (synAck)
        {
            AddPacket(new CapturedPacketInfo(
                sourceAddress,
                destinationAddress,
                tcpPacket.SourcePort,
                tcpPacket.DestinationPort,
                ScanProtocol.Tcp,
                ScanState.Open,
                DateTime.UtcNow));
            return;
        }

        bool rst = (flags & 4) == 4;
        if (rst)
        {
            AddPacket(new CapturedPacketInfo(
                sourceAddress,
                destinationAddress,
                tcpPacket.SourcePort,
                tcpPacket.DestinationPort,
                ScanProtocol.Tcp,
                ScanState.Closed,
                DateTime.UtcNow));
        }
    }

    private void AddPacket(CapturedPacketInfo packet)
    {
        lock (packetsLock)
        {
            packets.Add(packet);
            // nechavam si jen kratkou historii, aby slo sparovat opozdene odpovedi
            RemoveOldPackets();
        }
    }

    private string FindTcpState(ScanTarget target, int sourcePort, DateTime sentAt)
    {
        lock (packetsLock)
        {
            for (int i = 0; i < packets.Count; i++)
            {
                CapturedPacketInfo packet = packets[i];
                if (packet.ReceivedAt < sentAt)
                {
                    continue;
                }

                if (packet.Protocol != ScanProtocol.Tcp)
                {
                    continue;
                }

                if (!packet.SourceAddress.Equals(target.DestinationAddress))
                {
                    continue;
                }

                if (!packet.DestinationAddress.Equals(target.SourceAddress))
                {
                    continue;
                }

                if (packet.SourcePort != target.Port)
                {
                    continue;
                }

                if (packet.DestinationPort != sourcePort)
                {
                    continue;
                }

                return packet.State;
            }
        }

        return "";
    }
    private void RemoveOldPackets()
    {
        DateTime border = DateTime.UtcNow.AddSeconds(-10);
        packets.RemoveAll(packet => packet.ReceivedAt < border);
    }
}
