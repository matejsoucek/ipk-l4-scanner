namespace IpkL4Scan;

internal class ScanArguments
{
    public ScanArguments(string interfaceName, string host, int timeoutMs, List<int> tcpPorts, List<int> udpPorts)
    {
        InterfaceName = interfaceName;
        Host = host;
        TimeoutMs = timeoutMs;
        TcpPorts = tcpPorts;
        UdpPorts = udpPorts;
    }

    public string InterfaceName { get; }
    public string Host { get; }
    public int TimeoutMs { get; }
    public List<int> TcpPorts { get; }
    public List<int> UdpPorts { get; }
}
