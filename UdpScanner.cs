using System.Net;
using System.Net.Sockets;
namespace IpkL4Scan;

internal static class UdpScanner
{
    public static List<ScanResult> Scan(ScanTarget target, int timeoutMs)
    {
        string state = ScanState.Open;
        bool portClosed = IsPortClosed(target, timeoutMs);
        if (portClosed)
        {
            state = ScanState.Closed;
        }

        return CreateResult(target, state);
    }

    private static bool IsPortClosed(ScanTarget target, int timeoutMs)
    {
        Socket socket = new Socket(target.DestinationAddress.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        byte[] data = new byte[1];
        data[0] = 1;
        byte[] buffer = new byte[1024];

        try
        {
            // udp is simpler through a normal socket here and worked better than packet capture
            socket.Bind(new IPEndPoint(target.SourceAddress, 0));
            socket.Connect(new IPEndPoint(target.DestinationAddress, target.Port));
            socket.ReceiveTimeout = timeoutMs;
            socket.Send(data);
            socket.Receive(buffer);

            return false;
        }
        catch (SocketException exception)
        {
            if (exception.SocketErrorCode == SocketError.ConnectionRefused)
            {
                return true;
            }

            if (exception.SocketErrorCode == SocketError.TimedOut)
            {
                return false;
            }

            return false;
        }
        finally
        {
            socket.Close();
        }
    }

    private static List<ScanResult> CreateResult(ScanTarget target, string state)
    {
        List<ScanResult> results = new List<ScanResult>();
        results.Add(new ScanResult(target.DestinationAddress, target.Port, ScanProtocol.Udp, state));
        return results;
    }
}
