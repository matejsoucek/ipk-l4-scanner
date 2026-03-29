using System.Net;

namespace IpkL4Scan;

internal class HostResolveResult
{
    private HostResolveResult(bool isValid, string errorMessage, List<IPAddress> ipAddresses)
    {
        IsValid = isValid;
        ErrorMessage = errorMessage;
        IpAddresses = ipAddresses;
    }

    public bool IsValid { get; }
    public string ErrorMessage { get; }
    public List<IPAddress> IpAddresses { get; }

    public static HostResolveResult Ok(List<IPAddress> ipAddresses)
    {
        return new HostResolveResult(true, "", ipAddresses);
    }

    public static HostResolveResult Fail(string errorMessage)
    {
        return new HostResolveResult(false, errorMessage, new List<IPAddress>());
    }
}
