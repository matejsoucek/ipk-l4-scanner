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

        captureDevice.Filter = "tcp or icmp or icmp6";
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

    public bool WaitForUdpClosed(ScanTarget target, int sourcePort, DateTime sentAt, int timeoutMs)
    {
        DateTime timeoutAt = sentAt.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow <= timeoutAt)
        {
            bool closed = HasUdpClosed(target, sourcePort, sentAt);
            if (closed)
            {
                return true;
            }

            Thread.Sleep(10);
        }

        return false;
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
            return;
        }

        byte[]? payload = ipv4Packet.PayloadData;
        if (payload == null)
        {
            return;
        }

        if (payload.Length < 36)
        {
            return;
        }

        byte icmpType = payload[0];
        byte icmpCode = payload[1];
        if (icmpType != 3 || icmpCode != 3)
        {
            return;
        }

        int innerIpStart = 8;
        int innerIpHeaderLength = (payload[innerIpStart] & 15) * 4;
        if (payload.Length < innerIpStart + innerIpHeaderLength + 8)
        {
            return;
        }

        byte innerProtocol = payload[innerIpStart + 9];
        if (innerProtocol != 17)
        {
            return;
        }

        IPAddress sourceAddress = new IPAddress(new byte[]
        {
            payload[innerIpStart + 12],
            payload[innerIpStart + 13],
            payload[innerIpStart + 14],
            payload[innerIpStart + 15]
        });

        IPAddress destinationAddress = new IPAddress(new byte[]
        {
            payload[innerIpStart + 16],
            payload[innerIpStart + 17],
            payload[innerIpStart + 18],
            payload[innerIpStart + 19]
        });

        int udpStart = innerIpStart + innerIpHeaderLength;
        int sourcePort = (payload[udpStart] << 8) | payload[udpStart + 1];
        int destinationPort = (payload[udpStart + 2] << 8) | payload[udpStart + 3];

        AddPacket(new CapturedPacketInfo(
            sourceAddress,
            destinationAddress,
            sourcePort,
            destinationPort,
            ScanProtocol.Udp,
            ScanState.Closed,
            DateTime.UtcNow));
    }

    private void HandleIpv6Packet(IPv6Packet ipv6Packet)
    {
        TcpPacket tcpPacket = ipv6Packet.Extract<TcpPacket>();
        if (tcpPacket != null)
        {
            AddTcpPacket(ipv6Packet.SourceAddress, ipv6Packet.DestinationAddress, tcpPacket);
            return;
        }

        byte[]? payload = ipv6Packet.PayloadData;
        if (payload == null)
        {
            return;
        }

        if (payload.Length < 56)
        {
            return;
        }

        byte icmpType = payload[0];
        byte icmpCode = payload[1];
        if (icmpType != 1 || icmpCode != 4)
        {
            return;
        }

        int innerIpStart = 8;
        if (payload.Length < innerIpStart + 48)
        {
            return;
        }

        byte nextHeader = payload[innerIpStart + 6];
        if (nextHeader != 17)
        {
            return;
        }

        IPAddress sourceAddress = new IPAddress(new byte[]
        {
            payload[innerIpStart + 8], payload[innerIpStart + 9], payload[innerIpStart + 10], payload[innerIpStart + 11],
            payload[innerIpStart + 12], payload[innerIpStart + 13], payload[innerIpStart + 14], payload[innerIpStart + 15],
            payload[innerIpStart + 16], payload[innerIpStart + 17], payload[innerIpStart + 18], payload[innerIpStart + 19],
            payload[innerIpStart + 20], payload[innerIpStart + 21], payload[innerIpStart + 22], payload[innerIpStart + 23]
        });

        IPAddress destinationAddress = new IPAddress(new byte[]
        {
            payload[innerIpStart + 24], payload[innerIpStart + 25], payload[innerIpStart + 26], payload[innerIpStart + 27],
            payload[innerIpStart + 28], payload[innerIpStart + 29], payload[innerIpStart + 30], payload[innerIpStart + 31],
            payload[innerIpStart + 32], payload[innerIpStart + 33], payload[innerIpStart + 34], payload[innerIpStart + 35],
            payload[innerIpStart + 36], payload[innerIpStart + 37], payload[innerIpStart + 38], payload[innerIpStart + 39]
        });

        int udpStart = innerIpStart + 40;
        int sourcePort = (payload[udpStart] << 8) | payload[udpStart + 1];
        int destinationPort = (payload[udpStart + 2] << 8) | payload[udpStart + 3];

        AddPacket(new CapturedPacketInfo(
            sourceAddress,
            destinationAddress,
            sourcePort,
            destinationPort,
            ScanProtocol.Udp,
            ScanState.Closed,
            DateTime.UtcNow));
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

    private bool HasUdpClosed(ScanTarget target, int sourcePort, DateTime sentAt)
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

                if (packet.Protocol != ScanProtocol.Udp)
                {
                    continue;
                }

                if (!packet.SourceAddress.Equals(target.SourceAddress))
                {
                    continue;
                }

                if (!packet.DestinationAddress.Equals(target.DestinationAddress))
                {
                    continue;
                }

                if (packet.SourcePort != sourcePort)
                {
                    continue;
                }

                if (packet.DestinationPort != target.Port)
                {
                    continue;
                }

                return true;
            }
        }

        return false;
    }

    private void RemoveOldPackets()
    {
        DateTime border = DateTime.UtcNow.AddSeconds(-10);
        packets.RemoveAll(packet => packet.ReceivedAt < border);
    }
}
