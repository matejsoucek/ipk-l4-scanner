using System.Net;
using System.Net.Sockets;
using SharpPcap;

namespace IpkL4Scan;

internal static class UdpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs, string interfaceName)
    {
        using ICaptureDevice captureDevice = CaptureDeviceService.OpenDevice(interfaceName);

        int sourcePort = GetSourcePort(target.Port);
        string filter = BuildFilter(target);
        bool gotResponse = PacketCaptureService.WaitForPacket(
            captureDevice,
            filter,
            timeoutMs,
            () => SendPacket(target, sourcePort));

        if (gotResponse)
        {
            return CreateResult(target, ScanState.Closed);
        }

        return CreateResult(target, ScanState.Open);
    }

    private static int GetSourcePort(int port)
    {
        return 45000 + (port % 15000);
    }

    private static void SendPacket(ScanTarget target, int sourcePort)
    {
        Socket sendSocket = new Socket(target.DestinationAddress.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        byte[] data = new byte[1];
        data[0] = 1;

        try
        {
            sendSocket.Bind(new IPEndPoint(target.SourceAddress, sourcePort));
            sendSocket.SendTo(data, new IPEndPoint(target.DestinationAddress, target.Port));
        }
        finally
        {
            sendSocket.Close();
        }
    }

    private static string BuildFilter(ScanTarget target)
    {
        if (target.DestinationAddress.AddressFamily == AddressFamily.InterNetwork)
        {
            return "icmp and src host " + target.DestinationAddress + " and dst host " + target.SourceAddress;
        }

        if (target.DestinationAddress.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return "icmp6 and src host " + target.DestinationAddress + " and dst host " + target.SourceAddress;
        }

        return "";
    }

    private static List<ScanResult> CreateResult(ScanTarget target, string state)
    {
        List<ScanResult> results = new List<ScanResult>();
        results.Add(new ScanResult(target.DestinationAddress, target.Port, ScanProtocol.Udp, state));
        return results;
    }
}
