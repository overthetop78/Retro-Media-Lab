using System.Globalization;
using System.Net;

namespace RetroMediaLab.Network.Configuration;

public static class NatPortForwardParser
{
    public static IReadOnlyList<NatPortForward> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        var forwards = new List<NatPortForward>();
        int lineNumber = 0;
        foreach (var line in text.Split('\n'))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
                continue;
            try
            {
                string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length != 4)
                    throw new FormatException("Expected protocol, host ports, guest address and guest ports.");
                var protocols = fields[0].ToUpperInvariant() switch
                {
                    "TCP" => NatTransportProtocol.Tcp,
                    "UDP" => NatTransportProtocol.Udp,
                    "TCP+UDP" => NatTransportProtocol.Tcp | NatTransportProtocol.Udp,
                    _ => throw new FormatException("Expected TCP, UDP or TCP+UDP.")
                };
                var (hostFirst, hostLast) = ReadRange(fields[1]);
                var (guestFirst, guestLast) = ReadRange(fields[3]);
                var rule = new NatPortForward(IPAddress.Parse(fields[2]), hostFirst, hostLast, guestFirst, guestLast, protocols);
                if (forwards.Any(rule.ConflictsWith))
                    throw new FormatException("Overlapping host ports.");
                forwards.Add(rule);
            }
            catch (Exception error) when (error is FormatException or ArgumentException or OverflowException)
            {
                throw new FormatException($"Invalid NAT rule on line {lineNumber}. {error.Message}", error);
            }
        }
        return forwards;
    }

    private static (ushort First, ushort Last) ReadRange(string value)
    {
        int separator = value.IndexOf('-');
        if (separator < 0)
        {
            ushort port = ushort.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
            return (port, port);
        }
        return (ushort.Parse(value.AsSpan(0, separator), NumberStyles.None, CultureInfo.InvariantCulture),
            ushort.Parse(value.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture));
    }
}
