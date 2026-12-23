using System.Net;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using NetworkMode = RetroMediaLab.Network.EmulationNetworks.ConnectionMode;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private (NetworkMode? Mode, IPAddress? LocalAddress, string Gateway, bool HasExternalUplink) ConfigureDreamcastNetwork(DreamcastEmulator machine)
    {
        _dreamcast!.Network.ConfigureModemRevision(
            Machines.Dreamcast.Hardware.Modem.DreamcastModemRevisions.Resolve(GetOption(OptionConstants.DreamcastModemRevision)));
        _dreamcast!.Options.DCNetServer.Configure(GetOption(OptionConstants.DcNetServer));
        string bba = GetOption(OptionConstants.EmulateBba);
        _dreamcast!.Options.EmulateBba.Configure(bba == EmulationSettingConstants.Enabled || bool.TryParse(bba, out bool enabled) && enabled);
        _dreamcast!.Options.UseDCNet.Configure(GetOption(OptionConstants.UseDcNet) != EmulationSettingConstants.Disabled);
        IPAddress.TryParse(GetOption(OptionConstants.DcNetInterface), out var localAddress);
        string modeValue = GetOption(OptionConstants.DreamcastNetworkMode);
        bool tunnelsUdp = _dreamcast!.Options.EmulateBba.Value && modeValue == OptionConstants.UdpTunnelMode;
        NetworkMode? mode = null;
        if (tunnelsUdp)
            mode = NetworkMode.Tunnel;
        else if (_dreamcast!.Options.EmulateBba.Value && !string.IsNullOrWhiteSpace(modeValue))
        {
            if (!Enum.TryParse(modeValue, out NetworkMode selectedMode) || !Enum.IsDefined(selectedMode))
                throw new ArgumentException(DreamcastNetworkDiagnostics.InvalidEthernetMode, nameof(modeValue));
            mode = selectedMode;
        }
        string ethernetSwitch = GetOption(OptionConstants.DreamcastEthernetSwitch);
        if (mode is not (null or NetworkMode.Disconnected) && string.IsNullOrWhiteSpace(ethernetSwitch))
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.EthernetSwitchRequired);
        _dreamcast!.Network.ConfigureDcNet(machine.SetNetworkState, () => _dreamcast!.Options.DCNetServer.Value,
            localAddress,
            GetOption(OptionConstants.DreamcastMacAddress), ethernetSwitch,
            _dreamcast!.Options.EmulateBba.Value, mode);
        string bridgeAdapter = GetOption(OptionConstants.DreamcastBridgeAdapter);
        string tcpPeer = GetOption(OptionConstants.DreamcastTcpPeer);
        string tcpListen = GetOption(OptionConstants.DreamcastTcpListen);
        bool connectsTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpPeer);
        bool listensTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpListen);
        bool bridgesLan = mode == NetworkMode.Bridge || mode is null && !string.IsNullOrWhiteSpace(bridgeAdapter);
        if (mode == NetworkMode.Tunnel && !tunnelsUdp && !connectsTcp && !listensTcp)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.TunnelPeerRequired);
        string gateway = GetOption(OptionConstants.DreamcastGateway);
        if (mode == NetworkMode.Nat && string.IsNullOrWhiteSpace(gateway))
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.GatewayRequired);
        if (tunnelsUdp)
            _dreamcast!.Network.ConfigureUdpTunnel(GetOption(OptionConstants.DreamcastUdpLocal),
                GetOption(OptionConstants.DreamcastUdpPeer), _lifetime.Token);
        else if (_dreamcast!.Options.EmulateBba.Value && (connectsTcp || listensTcp))
        {
            if (bridgesLan || connectsTcp && listensTcp)
                throw new InvalidOperationException(DreamcastNetworkDiagnostics.UplinkChoice);
            if (connectsTcp)
                _dreamcast!.Network.ConfigureTcpTunnel(tcpPeer, _lifetime.Token);
            else
                _dreamcast!.Network.ConfigureTcpListener(tcpListen, _lifetime.Token);
        }
        else if (_dreamcast!.Options.EmulateBba.Value && bridgesLan)
            _dreamcast!.Network.ConfigureBridge(bridgeAdapter, GetOption(OptionConstants.DreamcastBridgeIpv4),
                GetOption(OptionConstants.DreamcastBridgeGateway),
                GetOption(OptionConstants.DreamcastBridgeDhcp) == EmulationSettingConstants.Enabled);
        return (mode, localAddress, gateway, connectsTcp || listensTcp || bridgesLan || tunnelsUdp);
    }

    private void CompleteDreamcastNetwork((NetworkMode? Mode, IPAddress? LocalAddress, string Gateway, bool HasExternalUplink) network)
    {
        _dreamcast!.Network.WriteBridgeIpv4();
        if (_dreamcast!.Options.EmulateBba.Value && network.Mode != NetworkMode.Disconnected && !network.HasExternalUplink)
            _dreamcast!.Network.ConfigureIpv4(GetOption(OptionConstants.DreamcastDhcpServer), GetOption(OptionConstants.DreamcastDhcpFirst),
                GetOption(OptionConstants.DreamcastDhcpLast), GetOption(OptionConstants.DreamcastDnsServer), network.Mode == NetworkMode.Internal ? string.Empty : network.Gateway,
                network.Mode == NetworkMode.Internal ? string.Empty : GetOption(OptionConstants.DreamcastNatForwards), network.LocalAddress,
                DreamcastDiscPath is null ? null : _dreamcast!.Settings.Content.GameId, GetOption(OptionConstants.DreamcastDhcpReservations));
    }
}
