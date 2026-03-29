using System.Net;

namespace IpkL4Scan;

internal class InterfaceInfo
{
    public InterfaceInfo(string name, List<IPAddress> ipv4Addresses, List<IPAddress> ipv6Addresses)
    {
        Name = name;
        Ipv4Addresses = ipv4Addresses;
        Ipv6Addresses = ipv6Addresses;
    }

    public string Name { get; }
    public List<IPAddress> Ipv4Addresses { get; }
    public List<IPAddress> Ipv6Addresses { get; }
}
