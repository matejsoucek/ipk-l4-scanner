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
}
