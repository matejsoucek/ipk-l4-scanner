using System.Net;
using System.Net.NetworkInformation;

namespace IpkL4Scan;

internal static class InterfaceService
{
    public static List<string> GetActiveInterfaceNames()
    {
        List<string> names = new List<string>();
        NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

        for (int i = 0; i < interfaces.Length; i++)
        {
            NetworkInterface item = interfaces[i];
            if (item.OperationalStatus == OperationalStatus.Up)
            {
                names.Add(item.Name);
            }
        }

        names.Sort(StringComparer.Ordinal);
        return names;
    }

    public static bool IsActiveInterfaceName(string interfaceName)
    {
        List<string> activeNames = GetActiveInterfaceNames();
        for (int i = 0; i < activeNames.Count; i++)
        {
            if (string.Equals(activeNames[i], interfaceName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static InterfaceInfo GetInterfaceInfo(string interfaceName)
    {
        NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

        for (int i = 0; i < interfaces.Length; i++)
        {
            NetworkInterface item = interfaces[i];
            if (item.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (!string.Equals(item.Name, interfaceName, StringComparison.Ordinal))
            {
                continue;
            }

            IPInterfaceProperties properties = item.GetIPProperties();
            List<IPAddress> ipv4Addresses = new List<IPAddress>();
            List<IPAddress> ipv6Addresses = new List<IPAddress>();

            for (int j = 0; j < properties.UnicastAddresses.Count; j++)
            {
                IPAddress address = properties.UnicastAddresses[j].Address;

                if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    ipv4Addresses.Add(address);
                }

                if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                {
                    ipv6Addresses.Add(address);
                }
            }

            InterfaceInfo interfaceInfo = new InterfaceInfo(item.Name, ipv4Addresses, ipv6Addresses);
            return interfaceInfo;
        }

        return new InterfaceInfo("", new List<IPAddress>(), new List<IPAddress>());
    }

    public static string GetInterfaceNameByAddress(IPAddress address)
    {
        NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

        for (int i = 0; i < interfaces.Length; i++)
        {
            NetworkInterface item = interfaces[i];
            if (item.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            IPInterfaceProperties properties = item.GetIPProperties();
            for (int j = 0; j < properties.UnicastAddresses.Count; j++)
            {
                IPAddress itemAddress = properties.UnicastAddresses[j].Address;
                if (itemAddress.Equals(address))
                {
                    return item.Name;
                }
            }
        }

        return "";
    }
}
