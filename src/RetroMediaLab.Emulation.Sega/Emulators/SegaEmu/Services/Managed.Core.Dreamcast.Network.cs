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
        DreamcastNetwork.ConfigureModemRevision(
            Machines.Dreamcast.Hardware.Modem.DreamcastModemRevisions.Resolve(GetOption(OptionConstants.DreamcastModemRevision)));
        DreamcastOptions.DCNetServer.Configure(GetOption(OptionConstants.DcNetServer));
        string bba = GetOption(OptionConstants.EmulateBba);
        DreamcastOptions.EmulateBba.Configure(bba == EmulationSettingConstants.Enabled || bool.TryParse(bba, out bool enabled) && enabled);
        DreamcastOptions.UseDCNet.Configure(GetOption(OptionConstants.UseDcNet) != EmulationSettingConstants.Disabled);
        IPAddress.TryParse(GetOption(OptionConstants.DcNetInterface), out var localAddress);
        string modeValue = GetOption(OptionConstants.DreamcastNetworkMode);
        bool tunnelsUdp = DreamcastOptions.EmulateBba.Value && modeValue == OptionConstants.UdpTunnelMode;
        NetworkMode? mode = null;
        if (tunnelsUdp)
            mode = NetworkMode.Tunnel;
        else if (DreamcastOptions.EmulateBba.Value && !string.IsNullOrWhiteSpace(modeValue))
        {
            if (!Enum.TryParse(modeValue, out NetworkMode selectedMode) || !Enum.IsDefined(selectedMode))
                throw new ArgumentException("Invalid Dreamcast Ethernet mode.", nameof(modeValue));
            mode = selectedMode;
        }
        string ethernetSwitch = GetOption(OptionConstants.DreamcastEthernetSwitch);
        if (mode is not (null or NetworkMode.Disconnected) && string.IsNullOrWhiteSpace(ethernetSwitch))
            throw new InvalidOperationException("The selected Ethernet mode requires a switch.");
        DreamcastNetwork.ConfigureDcNet(machine.SetNetworkState, () => DreamcastOptions.DCNetServer.Value,
            localAddress,
            GetOption(OptionConstants.DreamcastMacAddress), ethernetSwitch,
            DreamcastOptions.EmulateBba.Value, mode);
        string bridgeAdapter = GetOption(OptionConstants.DreamcastBridgeAdapter);
        string tcpPeer = GetOption(OptionConstants.DreamcastTcpPeer);
        string tcpListen = GetOption(OptionConstants.DreamcastTcpListen);
        bool connectsTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpPeer);
        bool listensTcp = !tunnelsUdp && (mode is null or NetworkMode.Tunnel) && !string.IsNullOrWhiteSpace(tcpListen);
        bool bridgesLan = mode == NetworkMode.Bridge || mode is null && !string.IsNullOrWhiteSpace(bridgeAdapter);
        if (mode == NetworkMode.Tunnel && !tunnelsUdp && !connectsTcp && !listensTcp)
            throw new InvalidOperationException("The TCP tunnel requires an address.");
        string gateway = GetOption(OptionConstants.DreamcastGateway);
        if (mode == NetworkMode.Nat && string.IsNullOrWhiteSpace(gateway))
            throw new InvalidOperationException("NAT requires an IPv4 gateway.");
        if (tunnelsUdp)
            DreamcastNetwork.ConfigureUdpTunnel(GetOption(OptionConstants.DreamcastUdpLocal),
                GetOption(OptionConstants.DreamcastUdpPeer), _lifetime.Token);
        else if (DreamcastOptions.EmulateBba.Value && (connectsTcp || listensTcp))
        {
            if (bridgesLan || connectsTcp && listensTcp)
                throw new InvalidOperationException("Choose one Ethernet uplink per switch.");
            if (connectsTcp)
                DreamcastNetwork.ConfigureTcpTunnel(tcpPeer, _lifetime.Token);
            else
                DreamcastNetwork.ConfigureTcpListener(tcpListen, _lifetime.Token);
        }
        else if (DreamcastOptions.EmulateBba.Value && bridgesLan)
            DreamcastNetwork.ConfigureBridge(bridgeAdapter, GetOption(OptionConstants.DreamcastBridgeIpv4),
                GetOption(OptionConstants.DreamcastBridgeGateway),
                GetOption(OptionConstants.DreamcastBridgeDhcp) == EmulationSettingConstants.Enabled);
        return (mode, localAddress, gateway, connectsTcp || listensTcp || bridgesLan || tunnelsUdp);
    }

    private void CompleteDreamcastNetwork((NetworkMode? Mode, IPAddress? LocalAddress, string Gateway, bool HasExternalUplink) network)
    {
        DreamcastNetwork.WriteBridgeIpv4();
        if (DreamcastOptions.EmulateBba.Value && network.Mode != NetworkMode.Disconnected && !network.HasExternalUplink)
            DreamcastNetwork.ConfigureIpv4(GetOption(OptionConstants.DreamcastDhcpServer), GetOption(OptionConstants.DreamcastDhcpFirst),
                GetOption(OptionConstants.DreamcastDhcpLast), GetOption(OptionConstants.DreamcastDnsServer), network.Mode == NetworkMode.Internal ? string.Empty : network.Gateway,
                network.Mode == NetworkMode.Internal ? string.Empty : GetOption(OptionConstants.DreamcastNatForwards), network.LocalAddress,
                DreamcastDiscPath is null ? null : DreamcastSettings.Content.GameId, GetOption(OptionConstants.DreamcastDhcpReservations));
    }
}
