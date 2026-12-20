using System.Globalization;
using System.Net;
using System.Net.Sockets;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using NetworkConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.NetworkConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Valide et présente les options réseau par les champs de configuration existants.</summary>
internal static class NetworkFunctions
{
    internal static EmulationNetworkEndpoint Endpoint(MachineConfiguration configuration, EconetSettings settings) =>
        new(ModuleId: configuration.ModuleId, ConfigurationId: configuration.Id, MachineId: configuration.MachineId,
            InterfaceId: NetworkConstants.Block, InterfaceType: EmulationNetworkInterfaceType.Econet, Network: EmulationNetworkType.Econet,
            Protocols: settings.Mode == NetworkConstants.Aun ? [EmulationNetworkProtocol.Econet, EmulationNetworkProtocol.Aun] : [EmulationNetworkProtocol.Econet],
            TransferFormat: settings.Mode == NetworkConstants.Disconnected ? EmulationNetworkTransferFormat.None
                : settings.Mode == NetworkConstants.Aun ? EmulationNetworkTransferFormat.AunPacket : EmulationNetworkTransferFormat.EconetFrame,
            Transport: settings.Mode == NetworkConstants.Disconnected ? EmulationNetworkTransport.None : EmulationNetworkTransport.Udp,
            IpAddress: settings.Mode == NetworkConstants.Disconnected ? null : settings.LocalEndPoint.Address,
            Port: settings.Mode == NetworkConstants.Disconnected ? null : settings.LocalEndPoint.Port,
            Addresses: [new(EmulationNetworkAddressType.EconetStation, StationAddress(settings.Station))]);

    private static string StationAddress(byte station) =>
        string.Format(CultureInfo.InvariantCulture, NetworkConstants.StationAddressFormat, NetworkConstants.LocalNetwork, station);

    internal static EconetPeer? Peer(EmulationNetworkEndpoint endpoint)
    {
        var address = endpoint.Addresses?.FirstOrDefault(item => item.Type == EmulationNetworkAddressType.EconetStation)?.Value.Split(NetworkConstants.StationAddressSeparator);
        if (endpoint.IpAddress is null || endpoint.IpAddress.AddressFamily != AddressFamily.InterNetwork || endpoint.Port is null
            || address is null || address.Length != NetworkConstants.AddressPartCount
            || !byte.TryParse(address[NetworkConstants.NetworkPartIndex], NumberStyles.None, CultureInfo.InvariantCulture, out var network)
            || !byte.TryParse(address[NetworkConstants.StationPartIndex], NumberStyles.None, CultureInfo.InvariantCulture, out var station)
            || station is < NetworkConstants.MinimumStation or > NetworkConstants.MaximumStation) return null;
        var ip = endpoint.IpAddress.Equals(IPAddress.Any) ? IPAddress.Loopback : endpoint.IpAddress;
        return new(network, station, new(ip, endpoint.Port.Value));
    }

    internal static EmulationNetworkCompatibility CanConnect(EconetSettings settings, EmulationNetworkEndpoint endpoint)
    {
        var peer = Peer(endpoint);
        if (peer is null) return EmulationNetworkCompatibility.NativeParametersMismatch;
        return peer.Network == NetworkConstants.LocalNetwork && peer.Station == settings.Station
            ? EmulationNetworkCompatibility.AddressConflict : EmulationNetworkCompatibility.Compatible;
    }

    internal static EconetSettings Read(MachineConfiguration configuration)
    {
        string Value(string key, string fallback) => configuration.Options.GetValueOrDefault(key, fallback);
        int Number(string key, int fallback) => int.TryParse(Value(key, fallback.ToString(CultureInfo.InvariantCulture)), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        var enabled = bool.TryParse(Value(NetworkConstants.Enabled, bool.FalseString), out var parsedEnabled) ? parsedEnabled : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        var station = Number(NetworkConstants.Station, NetworkConstants.DefaultStation); var clock = Number(NetworkConstants.ClockRate, NetworkConstants.DefaultClockRate); var port = Number(NetworkConstants.Port, NetworkConstants.DefaultPort);
        var mode = Value(NetworkConstants.Mode, NetworkConstants.Disconnected);
        if (station is < NetworkConstants.MinimumStation or > NetworkConstants.MaximumStation || port is < NetworkConstants.MinimumPort or > NetworkConstants.MaximumPort || !NetworkConstants.ClockRates.Contains(clock) || mode is not (NetworkConstants.Disconnected or NetworkConstants.RawUdp or NetworkConstants.Aun) || mode == NetworkConstants.Aun && station == 1) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        var bind = Value(NetworkConstants.BindAddress, "127.0.0.1");
        if (!IsIpv4(bind) || !IPAddress.TryParse(bind, out var address) || address.AddressFamily != AddressFamily.InterNetwork) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        var peers = new List<EconetPeer>();
        foreach (var item in Value(NetworkConstants.Peers, "").Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = item.Split('=', 2, StringSplitOptions.TrimEntries); var id = pair[0].Split('.');
            var endpointText = pair.Length == 2 ? pair[1] : string.Empty;
            var separator = endpointText.LastIndexOf(':');
            if (pair.Length != 2 || id.Length != 2 || !byte.TryParse(id[0], NumberStyles.None, CultureInfo.InvariantCulture, out var network) || !byte.TryParse(id[1], NumberStyles.None, CultureInfo.InvariantCulture, out var target) || target is 0 or 255 || separator <= 0 || !IsIpv4(endpointText[..separator]) || !IPEndPoint.TryParse(endpointText, out var endpoint) || endpoint.AddressFamily != AddressFamily.InterNetwork || endpoint.Port == 0 || peers.Any(peer => peer.Network == network && peer.Station == target)) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
            peers.Add(new(network, target, endpoint));
        }
        if (mode == NetworkConstants.Aun && peers.Select(peer => peer.EndPoint).Distinct().Count() != peers.Count) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        return new(enabled, (byte)station, clock, mode, new(address, port), peers.AsReadOnly());
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Describe(MachineConfiguration configuration)
    {
        var settings = Read(configuration);
        EmulationSettingsField Field(string key, string label, EmulationSettingsEditor editor, string value, IReadOnlyList<EmulationSettingsChoice>? choices = null, EmulationSettingsNumericRange? range = null, string? explanation = null) =>
            new(key, EmulationMachineTab.Ethernet, key is NetworkConstants.Mode or NetworkConstants.BindAddress or NetworkConstants.Port or NetworkConstants.Peers ? NetworkConstants.ConnectionBlock : NetworkConstants.Block, NetworkConstants.ResourcePrefix + label, editor, value, choices, IsEnabled: key == NetworkConstants.Enabled || settings.Enabled,
                ExplanationResourceKey: explanation, DetailedExplanationResourceKey: explanation is null ? null : explanation + ".Detailed",
                EnabledValue: bool.TrueString, DisabledValue: bool.FalseString, RefreshSettingsOnChange: key == NetworkConstants.Enabled, RequiresRestart: true, NumericRange: range)
            { IsMultiline = key == NetworkConstants.Peers };
        return [new(NetworkConstants.Block, EmulationMachineTab.Ethernet, NetworkConstants.ResourcePrefix + "Title",
        [
            Field(NetworkConstants.Enabled, "Enabled", EmulationSettingsEditor.Toggle, settings.Enabled.ToString()),
            Field(NetworkConstants.Station, "Station", EmulationSettingsEditor.Number, settings.Station.ToString(CultureInfo.InvariantCulture), range: new(NetworkConstants.MinimumStation, NetworkConstants.MaximumStation, 1), explanation: NetworkConstants.ResourcePrefix + "Station.Help"),
            Field(NetworkConstants.ClockRate, "Clock", EmulationSettingsEditor.Selection, settings.ClockRate.ToString(CultureInfo.InvariantCulture), NetworkConstants.ClockRates.Select(rate => new EmulationSettingsChoice(rate.ToString(CultureInfo.InvariantCulture), "", (rate / 1000).ToString(CultureInfo.InvariantCulture) + " kHz")).ToArray(), explanation: NetworkConstants.ResourcePrefix + "Clock.Help"),
            new(NetworkConstants.Firmware, EmulationMachineTab.Ethernet, NetworkConstants.Block, NetworkConstants.ResourcePrefix + "Rom", EmulationSettingsEditor.Path,
                configuration.Options.GetValueOrDefault(NetworkConstants.Firmware), IsEnabled: settings.Enabled && !SidewaysExpansionFunctions.ProvidesBank(configuration,
                    SidewaysExpansionFunctions.NativeBank(configuration, Machines.BbcMicro.Common.Constants.DiskConstants.NetworkBank)),
                DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)
        ], IsCompact: true),
        new(NetworkConstants.ConnectionBlock, EmulationMachineTab.Ethernet, NetworkConstants.ResourcePrefix + "Mode",
        [
            Field(NetworkConstants.Mode, "Mode", EmulationSettingsEditor.Selection, settings.Mode, [new(NetworkConstants.Disconnected, NetworkConstants.ResourcePrefix + "Disconnected"), new(NetworkConstants.RawUdp, NetworkConstants.ResourcePrefix + "Udp"), new(NetworkConstants.Aun, NetworkConstants.ResourcePrefix + "Aun")], explanation: NetworkConstants.ResourcePrefix + "Mode.Help"),
            Field(NetworkConstants.BindAddress, "BindAddress", EmulationSettingsEditor.IPv4, settings.LocalEndPoint.Address.ToString(), explanation: NetworkConstants.ResourcePrefix + "BindAddress.Help"),
            Field(NetworkConstants.Port, "Port", EmulationSettingsEditor.Number, settings.LocalEndPoint.Port.ToString(CultureInfo.InvariantCulture), range: new(NetworkConstants.MinimumPort, NetworkConstants.MaximumPort, 1), explanation: NetworkConstants.ResourcePrefix + "Port.Help"),
            Field(NetworkConstants.Peers, "Peers", EmulationSettingsEditor.Text, configuration.Options.GetValueOrDefault(NetworkConstants.Peers, ""), explanation: NetworkConstants.ResourcePrefix + "Peers.Help")
        ], IsCompact: true)];
    }

    private static bool IsIpv4(string value) => value.Split('.') is { Length: 4 } octets
        && octets.All(octet => octet.Length is >= 1 and <= 3 && octet.All(character => character is >= '0' and <= '9')
            && (octet.Length == 1 || octet[0] != '0') && byte.TryParse(octet, NumberStyles.None, CultureInfo.InvariantCulture, out _));
}
