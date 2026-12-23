using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Common.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
internal static class DreamcastNetworkDiagnostics
{
    internal static string Disconnected => ExceptionText.Get(CoreErrorResourceKeys.DcNetDisconnected);
    internal static string DiscoveryFailed(string error) => ExceptionText.Get(CoreErrorResourceKeys.DcNetDiscoveryFailed, error);
    internal static string ConnectedEthernet => ExceptionText.Get(CoreErrorResourceKeys.DcNetConnectedEthernet);
    internal static string ConnectedModem => ExceptionText.Get(CoreErrorResourceKeys.DcNetConnectedModem);
    internal static string ConnectionError(string error) => ExceptionText.Get(CoreErrorResourceKeys.DcNetConnectionError, error);
    internal static string ConnectionFailed => ExceptionText.Get(CoreErrorResourceKeys.DcNetConnectionFailed);
    internal static string SocketError(string error) => ExceptionText.Get(CoreErrorResourceKeys.DcNetSocketError, error);
    internal static string InvalidFrameSize(int size) => ExceptionText.Get(CoreErrorResourceKeys.DcNetInvalidFrameSize, size);
    internal static string DiscoveryNoReply(string name, object address) => ExceptionText.Get(CoreErrorResourceKeys.DcNetDiscoveryNoReply, name, address);
    internal static string DiscoveryPing(string name, object address, int ping, int count) => ExceptionText.Get(CoreErrorResourceKeys.DcNetDiscoveryPing, name, address, ping, count);
    internal static string EthernetBufferFull => ExceptionText.Get(CoreErrorResourceKeys.DcNetEthernetBufferFull);
    internal static string PppBufferFull => ExceptionText.Get(CoreErrorResourceKeys.DcNetPppBufferFull);
    internal static string ConfigureDcNetMessage21 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureDcNetMessage21);
    internal static string ConfigureDcNetMessage22 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureDcNetMessage22);
    internal static string ConfigureIpv4Message23 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureIpv4Message23);
    internal static string ConfigureIpv4Message24 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureIpv4Message24);
    internal static string ConfigureIpv4Message25 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureIpv4Message25);
    internal static string ConfigureIpv4Message26 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureIpv4Message26);
    internal static string ConfigureIpv4Message27 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureIpv4Message27);
    internal static string ConfigureBridgeMessage28 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureBridgeMessage28);
    internal static string ParseBridgeIpv4Message29 => ExceptionText.Get(CoreErrorResourceKeys.NetworkParseBridgeIpv4Message29);
    internal static string ParseBridgeIpv4Message30 => ExceptionText.Get(CoreErrorResourceKeys.NetworkParseBridgeIpv4Message30);
    internal static string WriteBridgeIpv4Message31 => ExceptionText.Get(CoreErrorResourceKeys.NetworkWriteBridgeIpv4Message31);
    internal static string ConfigureTcpTunnelMessage32 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureTcpTunnelMessage32);
    internal static string ConfigureTcpTunnelMessage33 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureTcpTunnelMessage33);
    internal static string ConfigureUdpTunnelMessage34 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureUdpTunnelMessage34);
    internal static string ConfigureUdpTunnelMessage35 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureUdpTunnelMessage35);
    internal static string ConfigureUdpTunnelMessage36 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureUdpTunnelMessage36);
    internal static string ConfigureTcpListenerMessage37 => ExceptionText.Get(CoreErrorResourceKeys.NetworkConfigureTcpListenerMessage37);
    internal static string ReadCidrMessage38 => ExceptionText.Get(CoreErrorResourceKeys.NetworkReadCidrMessage38);
    internal static string StartMessage39 => ExceptionText.Get(CoreErrorResourceKeys.NetworkSessionNotConfigured);
    internal static string MacUnicastRequired => ExceptionText.Get(CoreErrorResourceKeys.NetworkMacUnicastRequired);
    internal static string InvalidEthernetMode => ExceptionText.Get(CoreErrorResourceKeys.NetworkInvalidEthernetMode);
    internal static string EthernetSwitchRequired => ExceptionText.Get(CoreErrorResourceKeys.NetworkEthernetSwitchRequired);
    internal static string GatewayRequired => ExceptionText.Get(CoreErrorResourceKeys.NetworkGatewayRequired);
    internal static string UplinkChoice => ExceptionText.Get(CoreErrorResourceKeys.NetworkUplinkChoice);
    internal static string TunnelPeerRequired => ExceptionText.Get(CoreErrorResourceKeys.NetworkTunnelPeerRequired);
    internal static string UdpVersionMismatch => ExceptionText.Get(CoreErrorResourceKeys.NetworkUdpVersionMismatch);
    internal static string TapAdapterRequired => ExceptionText.Get(CoreErrorResourceKeys.NetworkTapAdapterRequired);
    internal static string EndpointRequired(string key) => ExceptionText.Get(CoreErrorResourceKeys.NetworkEndpointRequired, key);
}
