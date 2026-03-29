namespace IpkL4Scan;

internal class Program
{
    private static void Main(string[] args)
    {
        SignalState signalState = new SignalState();
        SignalService.Register(signalState);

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

        // -i on its own prints active interfaces as required by the assignment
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

        bool interfaceExists = InterfaceService.IsActiveInterfaceName(parseResult.Arguments.InterfaceName);
        if (!interfaceExists)
        {
            Console.Error.WriteLine("Neplatne rozhrani -i");
            Environment.Exit(1);
        }

        InterfaceInfo interfaceInfo = InterfaceService.GetInterfaceInfo(parseResult.Arguments.InterfaceName);

        HostResolveResult hostResolveResult = HostResolver.ResolveHost(parseResult.Arguments.Host);
        if (!hostResolveResult.IsValid)
        {
            Console.Error.WriteLine(hostResolveResult.ErrorMessage);
            Environment.Exit(1);
        }

        TargetBuildResult targetBuildResult = ScanTargetBuilder.BuildTargets(
            interfaceInfo,
            hostResolveResult.IpAddresses,
            parseResult.Arguments.TcpPorts,
            parseResult.Arguments.UdpPorts);
        if (!targetBuildResult.IsValid)
        {
            Console.Error.WriteLine(targetBuildResult.ErrorMessage);
            Environment.Exit(1);
        }

        List<ScanTarget> targets = targetBuildResult.Targets;
        if (signalState.IsStopRequested)
        {
            return;
        }

        List<ScanResult> results = ScanExecutor.Execute(
            targets,
            parseResult.Arguments.TimeoutMs,
            signalState);

        OutputWriter.WriteScanResults(results);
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
