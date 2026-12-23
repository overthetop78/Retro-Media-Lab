using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Network;
using RetroMediaLab.Network.Configuration;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetworkIdentity
{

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
        ValidateActiveSettings(configuration);
        if (Resolve(configuration) is not { } mac)
            return configuration;

        if (!PhysicalAddress.TryParse(mac, out var address))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureDcNetMessage21, nameof(configuration));
        byte[] bytes = address.GetAddressBytes();
        if (bytes.Length != 6 || (bytes[0] & 1) != 0 || !bytes.AsSpan().ContainsAnyExcept((byte)0))
            throw new ArgumentException(DreamcastNetworkDiagnostics.MacUnicastRequired, nameof(configuration));

        var options = new Dictionary<string, string>(configuration.Options ?? new Dictionary<string, string>(), StringComparer.Ordinal)
        {
            [OptionConstants.DreamcastMacAddressKey] = BitConverter.ToString(bytes).Replace('-', ':')
        };
        return configuration with { Options = options };
    }

    private static void ValidateActiveSettings(MachineConfiguration configuration)
    {
        string? Read(string key) => configuration.Options?.GetValueOrDefault(key);
        string? bba = Read(OptionConstants.EmulateBbaKey);
        if (bba != EmulationSettingConstants.Enabled && !(bool.TryParse(bba, out bool enabled) && enabled))
            return;

        string? selection = Read(OptionConstants.DreamcastNetworkModeKey);
        bool hasSwitch = !string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastEthernetSwitchKey));
        bool tcpPeer = !string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastTcpPeerKey));
        bool tcpListen = !string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastTcpListenKey));
        bool adapter = !string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastBridgeAdapterKey));
        bool automatic = string.IsNullOrWhiteSpace(selection);
        bool udp = selection == OptionConstants.UdpTunnelMode;
        if (!Enum.TryParse(selection, out EmulationNetworks.ConnectionMode mode) || !Enum.IsDefined(mode))
        {
            if (!automatic && !udp) throw new ArgumentException(DreamcastNetworkDiagnostics.InvalidEthernetMode, nameof(configuration));
        }
        if (!automatic && !udp && mode == EmulationNetworks.ConnectionMode.Disconnected) return;
        if (!automatic && !hasSwitch)
            throw new ArgumentException(DreamcastNetworkDiagnostics.EthernetSwitchRequired, nameof(configuration));
        if (mode == EmulationNetworks.ConnectionMode.Nat && string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastGatewayKey)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.GatewayRequired, nameof(configuration));
        if (!udp && (automatic || mode == EmulationNetworks.ConnectionMode.Tunnel)
            && (tcpPeer && tcpListen || automatic && adapter && (tcpPeer || tcpListen)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.UplinkChoice, nameof(configuration));
        if (!udp && mode == EmulationNetworks.ConnectionMode.Tunnel && !tcpPeer && !tcpListen)
            throw new ArgumentException(DreamcastNetworkDiagnostics.TunnelPeerRequired, nameof(configuration));
        if (udp)
        {
            var local = ValidateEndpoint(OptionConstants.DreamcastUdpLocalKey);
            var peer = ValidateEndpoint(OptionConstants.DreamcastUdpPeerKey);
            if (local.AddressFamily != peer.AddressFamily)
                throw new ArgumentException(DreamcastNetworkDiagnostics.UdpVersionMismatch, nameof(configuration));
        }
        else if (automatic || mode == EmulationNetworks.ConnectionMode.Tunnel)
        {
            if (tcpPeer) ValidateEndpoint(OptionConstants.DreamcastTcpPeerKey);
            if (tcpListen) ValidateEndpoint(OptionConstants.DreamcastTcpListenKey);
        }
        if (mode == EmulationNetworks.ConnectionMode.Bridge && !adapter)
            throw new ArgumentException(DreamcastNetworkDiagnostics.TapAdapterRequired, nameof(configuration));
        if (!hasSwitch) return;

        bool automaticLocal = string.IsNullOrWhiteSpace(selection)
            && string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastBridgeAdapterKey))
            && string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastTcpPeerKey))
            && string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastTcpListenKey));
        if (Read(OptionConstants.DreamcastBridgeDhcpKey) != EmulationSettingConstants.Enabled &&
            (mode == EmulationNetworks.ConnectionMode.Bridge ||
            string.IsNullOrWhiteSpace(selection) && !string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastBridgeAdapterKey))))
            DreamcastNetwork.ParseBridgeIpv4(Read(OptionConstants.DreamcastBridgeIpv4Key) ?? string.Empty,
                Read(OptionConstants.DreamcastBridgeGatewayKey) ?? string.Empty);
        if (automaticLocal || mode == EmulationNetworks.ConnectionMode.Nat)
            NatPortForwardParser.Parse(Read(OptionConstants.DreamcastNatForwardsKey));
        if (automaticLocal || mode is EmulationNetworks.ConnectionMode.Nat or EmulationNetworks.ConnectionMode.Internal)
        {
            var reservations = DhcpReservationParser.Parse(Read(OptionConstants.DreamcastDhcpReservationsKey));
            if (reservations.Count != 0 && string.IsNullOrWhiteSpace(Read(OptionConstants.DreamcastDhcpServerKey)))
                throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message23, nameof(configuration));
        }

        IPEndPoint ValidateEndpoint(string key)
        {
            string? value = Read(key);
            if (value is null || !IPEndPoint.TryParse(value, out var endpoint) || endpoint.Port == 0)
                throw new ArgumentException(DreamcastNetworkDiagnostics.EndpointRequired(key), nameof(configuration));
            return endpoint;
        }
    }
}
