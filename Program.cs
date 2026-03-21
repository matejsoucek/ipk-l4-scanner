namespace IpkL4Scan;

internal class Program
{
    private static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintHelp();
            return;
        }

        if (args.Contains("-h") || args.Contains("--help"))
        {
            PrintHelp();
            return;
        }

        if (args.Length == 1 && args[0] == "-i")
        {
            List<string> interfaceNames = InterfaceService.GetActiveInterfaceNames();
            for (int i = 0; i < interfaceNames.Count; i++)
            {
                Console.WriteLine(interfaceNames[i]);
            }
            return;
        }

        ParseResult parseResult = ArgumentParser.Parse(args);
        if (!parseResult.IsValid)
        {
            Console.Error.WriteLine(parseResult.ErrorMessage);
            Environment.Exit(1);
        }

        HostResolveResult hostResolveResult = HostResolver.ResolveHost(parseResult.Arguments.Host);
        if (!hostResolveResult.IsValid)
        {
            Console.Error.WriteLine(hostResolveResult.ErrorMessage);
            Environment.Exit(1);
        }

        List<ScanTarget> targets = ScanTargetBuilder.BuildTargets(
            hostResolveResult.IpAddresses,
            parseResult.Arguments.TcpPorts,
            parseResult.Arguments.UdpPorts);

        Console.Error.WriteLine("Argumenty jsou v poradku");
        Console.Error.WriteLine("Nalezeno ip adres: " + hostResolveResult.IpAddresses.Count);
        Console.Error.WriteLine("Pripraveno cilu pro scan: " + targets.Count);
    }

    private static void PrintHelp()
    {
        Console.WriteLine("./ipk-L4-scan -i INTERFACE [-u PORTS] [-t PORTS] HOST [-w TIMEOUT] [-h | --help]");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("./ipk-L4-scan -i eth0 -u 53,67 2001:67c:1220:809::93e5:917");
        Console.WriteLine("./ipk-L4-scan -i eth0 -w 1000 -t 80,443,8080 www.vutbr.cz");
    }
}

