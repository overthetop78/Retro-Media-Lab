using System.Net;
using System.Net.NetworkInformation;

namespace RetroMediaLab.Network.Configuration;

public static class DhcpReservationParser
{
    public static IReadOnlyDictionary<PhysicalAddress, IPAddress> Parse(string? text)
    {
        var reservations = new Dictionary<PhysicalAddress, IPAddress>();
        var addresses = new HashSet<IPAddress>();
        int lineNumber = 0;
        foreach (string line in (text ?? string.Empty).Split('\n'))
        {
            lineNumber++;
            string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0)
                continue;
            if (fields.Length != 2 || !PhysicalAddress.TryParse(fields[0], out var mac) ||
                !IPAddress.TryParse(fields[1], out var address) || address.ToString() != fields[1])
                throw new FormatException($"Expected a MAC address and an IPv4 address on DHCP reservation line {lineNumber}.");

            byte[] bytes = mac.GetAddressBytes();
            if (bytes.Length != 6 || (bytes[0] & 1) != 0 || bytes.All(value => value == 0) ||
                address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || address.Equals(IPAddress.Any))
                throw new FormatException($"Invalid MAC or IPv4 address on DHCP reservation line {lineNumber}.");
            if (!addresses.Add(address) || !reservations.TryAdd(mac, address))
                throw new FormatException($"Duplicate MAC or IPv4 address on DHCP reservation line {lineNumber}.");
        }
        return reservations;
    }
}
