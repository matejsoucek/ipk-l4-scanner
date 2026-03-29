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
        Socket socket = new Socket(target.DestinationAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

        try
        {
            socket.Bind(new IPEndPoint(target.SourceAddress, 0));
            IAsyncResult asyncResult = socket.BeginConnect(target.DestinationAddress, target.Port, null, null);
            bool connectedInTime = asyncResult.AsyncWaitHandle.WaitOne(timeoutMs);
            // treat timeout as filtered because the target neither accepted nor refused the connection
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

    private static List<ScanResult> CreateResult(ScanTarget target, string state)
    {
        List<ScanResult> results = new List<ScanResult>();
        results.Add(new ScanResult(target.DestinationAddress, target.Port, ScanProtocol.Tcp, state));
        return results;
    }
}
