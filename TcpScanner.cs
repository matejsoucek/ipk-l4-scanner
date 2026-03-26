using System.Net;
using System.Net.Sockets;
namespace IpkL4Scan;

internal static class TcpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs, CaptureSession captureSession)
    {
        int sourcePort = GetSourcePort(target.Port);
        byte[] packetBytes = BuildSynPacket(target, sourcePort);

        Thread.Sleep(20);
        DateTime sentAt = DateTime.UtcNow;
        SendPacket(target, packetBytes);
        string state = captureSession.WaitForTcpState(target, sourcePort, sentAt, timeoutMs);
        if (state == "")
        {
            Thread.Sleep(20);
            sentAt = DateTime.UtcNow;
            SendPacket(target, packetBytes);
            state = captureSession.WaitForTcpState(target, sourcePort, sentAt, timeoutMs);
        }

        if (state == "")
        {
            // kdyz se odpoved na syn nepodari zachytit, zkusim normalni connect
            // pomuze to lip odlisit closed a filtered
            state = ResolveStateWithConnect(target, timeoutMs);
        }

        return CreateResult(target, state);
    }

    private static int GetSourcePort(int port)
    {
        // staci jednoduchy odvozeny port, jen aby se daly sparovat odpovedi
        return 40000 + (port % 20000);
    }

    private static void SendPacket(ScanTarget target, byte[] packetBytes)
    {
        Socket sendSocket = new Socket(target.DestinationAddress.AddressFamily, SocketType.Raw, System.Net.Sockets.ProtocolType.Tcp);

        try
        {
            sendSocket.Bind(new IPEndPoint(target.SourceAddress, 0));
            // u raw tcp socketu je port uz v tcp hlavicce, tady nechavam endpoint s nulou
            sendSocket.SendTo(packetBytes, new IPEndPoint(target.DestinationAddress, 0));
        }
        finally
        {
            sendSocket.Close();
        }
    }

    private static string ResolveStateWithConnect(ScanTarget target, int timeoutMs)
    {
        Socket socket = new Socket(target.DestinationAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

        try
        {
            IAsyncResult asyncResult = socket.BeginConnect(target.DestinationAddress, target.Port, null, null);
            bool connectedInTime = asyncResult.AsyncWaitHandle.WaitOne(timeoutMs);
            if (!connectedInTime)
            {
                return ScanState.Filtered;
            }

            socket.EndConnect(asyncResult);
            return ScanState.Open;
        }
        catch (SocketException exception)
        {
            if (exception.SocketErrorCode == SocketError.ConnectionRefused)
            {
                return ScanState.Closed;
            }

            if (exception.SocketErrorCode == SocketError.TimedOut)
            {
                return ScanState.Filtered;
            }

            return ScanState.Filtered;
        }
        finally
        {
            socket.Close();
        }
    }

    private static byte[] BuildSynPacket(ScanTarget target, int sourcePort)
    {
        byte[] tcpHeader = new byte[20];

        WriteUInt16(tcpHeader, 0, (ushort)sourcePort);
        WriteUInt16(tcpHeader, 2, (ushort)target.Port);
        WriteUInt32(tcpHeader, 4, (uint)(target.Port * 1000));
        WriteUInt32(tcpHeader, 8, 0);
        tcpHeader[12] = 80;
        tcpHeader[13] = 2;
        WriteUInt16(tcpHeader, 14, 8192);
        WriteUInt16(tcpHeader, 16, 0);
        WriteUInt16(tcpHeader, 18, 0);

        byte[] checksumInput = BuildChecksumInput(target, tcpHeader);
        ushort checksum = ComputeChecksum(checksumInput);
        WriteUInt16(tcpHeader, 16, checksum);

        return tcpHeader;
    }

    private static byte[] BuildChecksumInput(ScanTarget target, byte[] tcpHeader)
    {
        if (target.SourceAddress.AddressFamily == AddressFamily.InterNetwork)
        {
            return BuildIpv4ChecksumInput(target, tcpHeader);
        }

        return BuildIpv6ChecksumInput(target, tcpHeader);
    }

    private static byte[] BuildIpv4ChecksumInput(ScanTarget target, byte[] tcpHeader)
    {
        byte[] result = new byte[12 + tcpHeader.Length];
        byte[] sourceAddressBytes = target.SourceAddress.GetAddressBytes();
        byte[] destinationAddressBytes = target.DestinationAddress.GetAddressBytes();

        Array.Copy(sourceAddressBytes, 0, result, 0, sourceAddressBytes.Length);
        Array.Copy(destinationAddressBytes, 0, result, 4, destinationAddressBytes.Length);
        result[8] = 0;
        result[9] = 6;
        WriteUInt16(result, 10, (ushort)tcpHeader.Length);
        Array.Copy(tcpHeader, 0, result, 12, tcpHeader.Length);

        return result;
    }

    private static byte[] BuildIpv6ChecksumInput(ScanTarget target, byte[] tcpHeader)
    {
        byte[] result = new byte[40 + tcpHeader.Length];
        byte[] sourceAddressBytes = target.SourceAddress.GetAddressBytes();
        byte[] destinationAddressBytes = target.DestinationAddress.GetAddressBytes();

        Array.Copy(sourceAddressBytes, 0, result, 0, sourceAddressBytes.Length);
        Array.Copy(destinationAddressBytes, 0, result, 16, destinationAddressBytes.Length);
        WriteUInt32(result, 32, (uint)tcpHeader.Length);
        result[39] = 6;
        Array.Copy(tcpHeader, 0, result, 40, tcpHeader.Length);

        return result;
    }

    private static ushort ComputeChecksum(byte[] data)
    {
        uint sum = 0;
        int index = 0;

        while (index + 1 < data.Length)
        {
            ushort value = (ushort)((data[index] << 8) | data[index + 1]);
            sum += value;
            index += 2;
        }

        if (index < data.Length)
        {
            ushort value = (ushort)(data[index] << 8);
            sum += value;
        }

        while ((sum >> 16) != 0)
        {
            sum = (sum & 65535) + (sum >> 16);
        }

        return (ushort)~sum;
    }

    private static void WriteUInt16(byte[] buffer, int startIndex, ushort value)
    {
        buffer[startIndex] = (byte)(value >> 8);
        buffer[startIndex + 1] = (byte)(value & 255);
    }

    private static void WriteUInt32(byte[] buffer, int startIndex, uint value)
    {
        buffer[startIndex] = (byte)(value >> 24);
        buffer[startIndex + 1] = (byte)((value >> 16) & 255);
        buffer[startIndex + 2] = (byte)((value >> 8) & 255);
        buffer[startIndex + 3] = (byte)(value & 255);
    }

    private static List<ScanResult> CreateResult(ScanTarget target, string state)
    {
        List<ScanResult> results = new List<ScanResult>();
        results.Add(new ScanResult(target.DestinationAddress, target.Port, ScanProtocol.Tcp, state));
        return results;
    }
}
