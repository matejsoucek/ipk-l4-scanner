using System.Net;
using System.Net.Sockets;

namespace IpkL4Scan;

internal static class ScanTargetBuilder
{
    public static TargetBuildResult BuildTargets(
        InterfaceInfo interfaceInfo,
        List<IPAddress> ipAddresses,
        List<int> tcpPorts,
        List<int> udpPorts)
    {
        List<ScanTarget> targets = new List<ScanTarget>();

        for (int i = 0; i < ipAddresses.Count; i++)
        {
            IPAddress destinationAddress = ipAddresses[i];
            IPAddress sourceAddress = GetSourceAddress(interfaceInfo, destinationAddress);
            bool sourceAddressWasFound = IsValidSourceAddress(sourceAddress);
            if (!sourceAddressWasFound)
            {
                return TargetBuildResult.Fail(
                    "Rozhrani nema vhodnou lokalni adresu pro cil " + destinationAddress);
            }

            for (int j = 0; j < tcpPorts.Count; j++)
            {
                targets.Add(new ScanTarget(sourceAddress, destinationAddress, tcpPorts[j], ScanProtocol.Tcp));
            }

            for (int j = 0; j < udpPorts.Count; j++)
            {
                targets.Add(new ScanTarget(sourceAddress, destinationAddress, udpPorts[j], ScanProtocol.Udp));
            }
        }

        return TargetBuildResult.Ok(targets);
    }

    private static IPAddress GetSourceAddress(InterfaceInfo interfaceInfo, IPAddress destinationAddress)
    {
        // pro tenhle projekt beru prvni adresu spravne rodiny z vybraneho rozhrani
        if (destinationAddress.AddressFamily == AddressFamily.InterNetwork)
        {
            if (interfaceInfo.Ipv4Addresses.Count == 0)
            {
                return IPAddress.None;
            }

            return interfaceInfo.Ipv4Addresses[0];
        }

        if (destinationAddress.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (interfaceInfo.Ipv6Addresses.Count == 0)
            {
                return IPAddress.IPv6None;
            }

            return interfaceInfo.Ipv6Addresses[0];
        }

        return IPAddress.None;
    }

    private static bool IsValidSourceAddress(IPAddress address)
    {
        if (address.Equals(IPAddress.None))
        {
            return false;
        }

        if (address.Equals(IPAddress.IPv6None))
        {
            return false;
        }

        return true;
    }
}
