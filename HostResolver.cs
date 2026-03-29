using System.Net;

namespace IpkL4Scan;

internal static class HostResolver
{
    public static HostResolveResult ResolveHost(string host)
    {
        try
        {
            IPAddress[] addresses = Dns.GetHostAddresses(host);
            List<IPAddress> uniqueAddresses = new List<IPAddress>();

            // keep only unique addresses so the same target is not scanned more than once
            for (int i = 0; i < addresses.Length; i++)
            {
                IPAddress item = addresses[i];
                if (!uniqueAddresses.Contains(item))
                {
                    uniqueAddresses.Add(item);
                }
            }

            if (uniqueAddresses.Count == 0)
            {
                return HostResolveResult.Fail("Host nema zadnou ip adresu");
            }

            return HostResolveResult.Ok(uniqueAddresses);
        }
        catch
        {
            return HostResolveResult.Fail("Nepovedlo se prevest host na ip");
        }
    }
}
