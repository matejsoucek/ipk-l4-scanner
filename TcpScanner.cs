using System.Net;
using System.Net.Sockets;

namespace IpkL4Scan;

internal static class TcpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs)
    {
        string state = GetState(target, timeoutMs);
        return CreateResult(target, state);
    }

    private static string GetState(ScanTarget target, int timeoutMs)
    {
        int sourcePort = 40000 + (target.Port % 20000);

        using Socket sendSocket = new Socket(
            target.DestinationAddress.AddressFamily,
            SocketType.Raw,
            ProtocolType.Tcp);
        using Socket receiveSocket = new Socket(
            target.DestinationAddress.AddressFamily,
            SocketType.Raw,
            ProtocolType.Tcp);

        sendSocket.Bind(new IPEndPoint(target.SourceAddress, 0));
        receiveSocket.Bind(new IPEndPoint(target.SourceAddress, 0));

        if (TryScanOnce(sendSocket, receiveSocket, target, sourcePort, timeoutMs, out string state))
        {
            return state;
        }

        if (TryScanOnce(sendSocket, receiveSocket, target, sourcePort, timeoutMs, out state))
        {
            return state;
        }

        return ScanState.Filtered;
    }

    private static bool TryScanOnce(
        Socket sendSocket,
        Socket receiveSocket,
        ScanTarget target,
        int sourcePort,
        int timeoutMs,
        out string state)
    {
        byte[] packet = BuildSynPacket(target.SourceAddress, target.DestinationAddress, sourcePort, target.Port);
        sendSocket.SendTo(packet, new IPEndPoint(target.DestinationAddress, 0));

        return TryReadResponse(receiveSocket, target, sourcePort, timeoutMs, out state);
    }

    private static bool TryReadResponse(
        Socket receiveSocket,
        ScanTarget target,
        int sourcePort,
        int timeoutMs,
        out string state)
    {
        state = "";
        byte[] buffer = new byte[4096];
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow < deadline)
        {
            TimeSpan remaining = deadline - DateTime.UtcNow;
            int waitMs = Math.Max(1, (int)remaining.TotalMilliseconds);

            try
            {
                receiveSocket.ReceiveTimeout = waitMs;
                int received = receiveSocket.Receive(buffer);
                if (received <= 0)
                {
                    continue;
                }

                if (!TryParsePacket(buffer, received, target, sourcePort, out bool synAck, out bool rst))
                {
                    continue;
                }

                if (synAck)
                {
                    state = ScanState.Open;
                    return true;
                }

                if (rst)
                {
                    state = ScanState.Closed;
                    return true;
                }
            }
            catch (SocketException exception)
            {
                if (exception.SocketErrorCode == SocketError.TimedOut)
                {
                    return false;
                }
            }
        }

        return false;
    }

    private static bool TryParsePacket(
        byte[] buffer,
        int length,
        ScanTarget target,
        int sourcePort,
        out bool synAck,
        out bool rst)
    {
        synAck = false;
        rst = false;

        if (length < 20)
        {
            return false;
        }

        int version = (buffer[0] >> 4) & 0x0F;
        if (version == 4)
        {
            return TryParseIpv4Packet(buffer, length, target, sourcePort, out synAck, out rst);
        }

        if (version == 6)
        {
            return TryParseIpv6Packet(buffer, length, target, sourcePort, out synAck, out rst);
        }

        return TryParseTcpSegment(buffer, 0, length, target, sourcePort, out synAck, out rst);
    }

    private static bool TryParseIpv4Packet(
        byte[] buffer,
        int length,
        ScanTarget target,
        int sourcePort,
        out bool synAck,
        out bool rst)
    {
        synAck = false;
        rst = false;

        int headerLength = (buffer[0] & 0x0F) * 4;
        if (length < headerLength + 20 || headerLength < 20)
        {
            return false;
        }

        IPAddress sourceAddress = new IPAddress(buffer.AsSpan(12, 4));
        IPAddress destinationAddress = new IPAddress(buffer.AsSpan(16, 4));

        if (!sourceAddress.Equals(target.DestinationAddress) || !destinationAddress.Equals(target.SourceAddress))
        {
            return false;
        }

        return TryParseTcpSegment(buffer, headerLength, length - headerLength, target, sourcePort, out synAck, out rst);
    }

    private static bool TryParseIpv6Packet(
        byte[] buffer,
        int length,
        ScanTarget target,
        int sourcePort,
        out bool synAck,
        out bool rst)
    {
        synAck = false;
        rst = false;

        const int ipv6HeaderLength = 40;
        if (length < ipv6HeaderLength + 20)
        {
            return false;
        }

        IPAddress sourceAddress = new IPAddress(buffer.AsSpan(8, 16));
        IPAddress destinationAddress = new IPAddress(buffer.AsSpan(24, 16));

        if (!sourceAddress.Equals(target.DestinationAddress) || !destinationAddress.Equals(target.SourceAddress))
        {
            return false;
        }

        return TryParseTcpSegment(buffer, ipv6HeaderLength, length - ipv6HeaderLength, target, sourcePort, out synAck, out rst);
    }

    private static bool TryParseTcpSegment(
        byte[] buffer,
        int offset,
        int length,
        ScanTarget target,
        int sourcePort,
        out bool synAck,
        out bool rst)
    {
        synAck = false;
        rst = false;

        if (length < 20)
        {
            return false;
        }

        int packetSourcePort = ReadUInt16(buffer, offset);
        int packetDestinationPort = ReadUInt16(buffer, offset + 2);

        if (packetSourcePort != target.Port || packetDestinationPort != sourcePort)
        {
            return false;
        }

        byte flags = buffer[offset + 13];
        synAck = (flags & 0x12) == 0x12;
        rst = (flags & 0x04) == 0x04;
        return synAck || rst;
    }

    private static byte[] BuildSynPacket(IPAddress sourceAddress, IPAddress destinationAddress, int sourcePort, int destinationPort)
    {
        byte[] packet = new byte[20];

        WriteUInt16(packet, 0, sourcePort);
        WriteUInt16(packet, 2, destinationPort);
        WriteUInt32(packet, 4, 1);
        WriteUInt32(packet, 8, 0);
        packet[12] = 0x50;
        packet[13] = 0x02;
        WriteUInt16(packet, 14, 8192);
        WriteUInt16(packet, 16, 0);
        WriteUInt16(packet, 18, 0);

        ushort checksum = sourceAddress.AddressFamily == AddressFamily.InterNetwork
            ? ComputeIpv4Checksum(packet, sourceAddress, destinationAddress)
            : ComputeIpv6Checksum(packet, sourceAddress, destinationAddress);

        WriteUInt16(packet, 16, checksum);
        return packet;
    }

    private static ushort ComputeIpv4Checksum(byte[] packet, IPAddress sourceAddress, IPAddress destinationAddress)
    {
        byte[] pseudoHeader = new byte[12 + packet.Length];

        sourceAddress.GetAddressBytes().CopyTo(pseudoHeader, 0);
        destinationAddress.GetAddressBytes().CopyTo(pseudoHeader, 4);
        pseudoHeader[8] = 0;
        pseudoHeader[9] = (byte)ProtocolType.Tcp;
        WriteUInt16(pseudoHeader, 10, packet.Length);
        packet.CopyTo(pseudoHeader, 12);

        return CalculateChecksum(pseudoHeader);
    }

    private static ushort ComputeIpv6Checksum(byte[] packet, IPAddress sourceAddress, IPAddress destinationAddress)
    {
        byte[] pseudoHeader = new byte[40 + packet.Length];

        sourceAddress.GetAddressBytes().CopyTo(pseudoHeader, 0);
        destinationAddress.GetAddressBytes().CopyTo(pseudoHeader, 16);
        WriteUInt32(pseudoHeader, 32, (uint)packet.Length);
        pseudoHeader[39] = (byte)ProtocolType.Tcp;
        packet.CopyTo(pseudoHeader, 40);

        return CalculateChecksum(pseudoHeader);
    }

    private static ushort CalculateChecksum(byte[] data)
    {
        uint sum = 0;

        for (int i = 0; i < data.Length; i += 2)
        {
            ushort word = i + 1 < data.Length
                ? (ushort)((data[i] << 8) | data[i + 1])
                : (ushort)(data[i] << 8);

            sum += word;
        }

        while ((sum >> 16) != 0)
        {
            sum = (sum & 0xFFFF) + (sum >> 16);
        }

        return (ushort)~sum;
    }

    private static int ReadUInt16(byte[] buffer, int offset)
    {
        return (buffer[offset] << 8) | buffer[offset + 1];
    }

    private static void WriteUInt16(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)((value >> 8) & 0xFF);
        buffer[offset + 1] = (byte)(value & 0xFF);
    }

    private static void WriteUInt32(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)((value >> 24) & 0xFF);
        buffer[offset + 1] = (byte)((value >> 16) & 0xFF);
        buffer[offset + 2] = (byte)((value >> 8) & 0xFF);
        buffer[offset + 3] = (byte)(value & 0xFF);
    }

    private static List<ScanResult> CreateResult(ScanTarget target, string state)
    {
        return new List<ScanResult>
        {
            new ScanResult(target.DestinationAddress, target.Port, ScanProtocol.Tcp, state)
        };
    }
}
