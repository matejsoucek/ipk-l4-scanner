namespace IpkL4Scan;

internal static class ArgumentParser
{
    public static ParseResult Parse(string[] args)
    {
        string interfaceName = "";
        string host = "";
        int timeoutMs = 1000;
        List<int> tcpPorts = new List<int>();
        List<int> udpPorts = new List<int>();

        int index = 0;
        while (index < args.Length)
        {
            string argument = args[index];

            if (argument == "-i")
            {
                string value = ReadOptionValue(args, index);
                if (value == "")
                {
                    return ParseResult.Fail("chyba: chybi hodnota -i");
                }

                interfaceName = value;
                index += 2;
                continue;
            }

            if (argument == "-t")
            {
                string value = ReadOptionValue(args, index);
                if (value == "")
                {
                    return ParseResult.Fail("chyba: chybi hodnota -t");
                }

                List<int> ports = ParsePorts(value);
                if (ports.Count == 0)
                {
                    return ParseResult.Fail("chyba: spatny format tcp portu");
                }

                tcpPorts = ports;
                index += 2;
                continue;
            }

            if (argument == "-u")
            {
                string value = ReadOptionValue(args, index);
                if (value == "")
                {
                    return ParseResult.Fail("chyba: chybi hodnota -u");
                }

                List<int> ports = ParsePorts(value);
                if (ports.Count == 0)
                {
                    return ParseResult.Fail("chyba: spatny format udp portu");
                }

                udpPorts = ports;
                index += 2;
                continue;
            }

            if (argument == "-w")
            {
                string value = ReadOptionValue(args, index);
                if (value == "")
                {
                    return ParseResult.Fail("chyba: chybi hodnota -w");
                }

                bool timeoutParsed = int.TryParse(value, out timeoutMs);
                if (!timeoutParsed || timeoutMs <= 0)
                {
                    return ParseResult.Fail("chyba: timeout musi byt kladne cislo");
                }

                index += 2;
                continue;
            }

            if (argument.StartsWith("-"))
            {
                return ParseResult.Fail("chyba: neznamy argument " + argument);
            }

            if (host != "")
            {
                return ParseResult.Fail("chyba: host muze byt jen jeden");
            }

            host = argument;
            index += 1;
        }

        if (interfaceName == "")
        {
            return ParseResult.Fail("chyba: chybi povinne -i");
        }

        if (host == "")
        {
            return ParseResult.Fail("chyba: chybi host");
        }

        if (tcpPorts.Count == 0 && udpPorts.Count == 0)
        {
            return ParseResult.Fail("chyba: musis zadat -t nebo -u");
        }

        ScanArguments parsedArguments = new ScanArguments(interfaceName, host, timeoutMs, tcpPorts, udpPorts);
        return ParseResult.Ok(parsedArguments);
    }

    private static string ReadOptionValue(string[] args, int optionIndex)
    {
        int valueIndex = optionIndex + 1;
        if (valueIndex >= args.Length)
        {
            return "";
        }

        string value = args[valueIndex];
        if (value.StartsWith("-"))
        {
            return "";
        }

        return value;
    }

    private static List<int> ParsePorts(string input)
    {
        List<int> result = new List<int>();
        if (input == "")
        {
            return result;
        }

        if (input.Contains(","))
        {
            string[] parts = input.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                int port = ParseSinglePort(parts[i]);
                if (port == 0)
                {
                    return new List<int>();
                }

                if (!result.Contains(port))
                {
                    result.Add(port);
                }
            }

            return result;
        }

        if (input.Contains("-"))
        {
            return ParsePortRange(input);
        }

        int singlePort = ParseSinglePort(input);
        if (singlePort == 0)
        {
            return new List<int>();
        }

        result.Add(singlePort);
        return result;
    }

    private static int ParseSinglePort(string text)
    {
        bool isParsed = int.TryParse(text, out int port);
        if (!isParsed)
        {
            return 0;
        }

        if (port < 1 || port > 65535)
        {
            return 0;
        }

        return port;
    }

    private static List<int> ParsePortRange(string text)
    {
        List<int> result = new List<int>();
        string[] parts = text.Split('-', StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return result;
        }

        int start = ParseSinglePort(parts[0]);
        int end = ParseSinglePort(parts[1]);
        if (start == 0 || end == 0 || start > end)
        {
            return result;
        }

        for (int port = start; port <= end; port++)
        {
            result.Add(port);
        }

        return result;
    }
}
