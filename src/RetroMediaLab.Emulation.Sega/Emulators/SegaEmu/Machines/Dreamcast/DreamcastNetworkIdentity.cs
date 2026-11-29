using System.Net.NetworkInformation;
using System.Security.Cryptography;
using RetroMediaLab.Network.Configuration;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetworkIdentity
{
    internal const string MacLabel = "MAC";

    internal static string? Resolve(MachineConfiguration configuration)
    {
        string? configured = configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastMacAddressKey);
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim();
        if (configuration.Id == Guid.Empty)
            return null;

        byte[] bytes = SHA256.HashData(configuration.Id.ToByteArray());
        bytes[0] = (byte)((bytes[0] & 0xfc) | 0x02);
        return BitConverter.ToString(bytes, 0, 6).Replace('-', ':');
    }

    internal static MachineConfiguration ForPersistence(MachineConfiguration configuration)
    {
        if (configuration.Model != ModelConstants.Dreamcast || configuration.EmulatorId != CoreConstants.Id)
            return configuration;
        NatPortForwardParser.Parse(configuration.Options?.GetValueOrDefault(OptionConstants.DreamcastNatForwardsKey));
        if (Resolve(configuration) is not { } mac)
            return configuration;

        if (!PhysicalAddress.TryParse(mac, out var address))
            throw new ArgumentException("Invalid Ethernet MAC address.", nameof(configuration));
        byte[] bytes = address.GetAddressBytes();
        if (bytes.Length != 6 || (bytes[0] & 1) != 0 || !bytes.AsSpan().ContainsAnyExcept((byte)0))
            throw new ArgumentException("A nonzero unicast Ethernet address is required.", nameof(configuration));

        var options = new Dictionary<string, string>(configuration.Options ?? new Dictionary<string, string>(), StringComparer.Ordinal)
        {
            [OptionConstants.DreamcastMacAddressKey] = BitConverter.ToString(bytes).Replace('-', ':')
        };
        return configuration with { Options = options };
    }
}
