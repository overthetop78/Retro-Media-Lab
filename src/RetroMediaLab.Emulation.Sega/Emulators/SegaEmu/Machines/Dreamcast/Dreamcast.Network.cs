using System.Diagnostics;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Network;
using RetroMediaLab.Network.Backends.PicoTcp;
using RetroMediaLab.Network.Configuration;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetwork
{
    private static readonly Hardware.Bba.Bba Broadband = new(new Hardware.Bba.BbaHostBinding());

    internal static Hardware.Modem.DreamcastModem Modem { get; private set; } = new(new Hardware.Modem.DreamcastModemHost());
    internal static void ConfigureModemRevision(RetroMediaLab.Chips.Network.Rockwell.R6785.R6785Revision revision)
    {
        if (Modem.Chip.Revision == revision)
            return;
        Modem.Dispose();
        Modem = new(new Hardware.Modem.DreamcastModemHost(), revision);
    }
    internal static INetworkSession? Transport { get; private set; }
    internal static Action<bool>? PciInterruptChanged { get; set; }
    internal static Action<bool>? ExpansionInterruptChanged { get; set; }
    internal static bool BroadbandAdapterEnabled { get; set; }
    private static void BindTransport(INetworkSession? transport) => Transport = transport;
    internal static void ConfigureBroadbandMacAddress(ReadOnlySpan<byte> address) => Broadband.ConfigureMacAddress(address);
    internal static int TryReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => Broadband.ReceiveFrame(frame);
    internal static void ReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => Broadband.ReceiveFrame(frame);
    internal static uint ReadBroadbandMemory(uint address, uint size) => Broadband.ReadMem(address, size);
    internal static void WriteBroadbandMemory(uint address, uint data, uint size) => Broadband.WriteMem(address, data, size);
    internal static void TerminateBroadbandAdapter() => Broadband.Term();

    private static DreamcastSwitchTransport? _switchTransport;
    private static string? _switchName;
    private static EmulationNetworks.ServicesConnection? _switchServices;
    private static string? _forwardProfiles;
    private static IAsyncDisposable? _switchBridge;
    private static (uint Address, uint Mask, uint Broadcast, uint Gateway)? _bridgeIpv4;
    private static bool _bridgeDhcp;
    public static void SetBroadbandAdapterEnabled(bool enabled) => DreamcastNetwork.BroadbandAdapterEnabled = enabled;
    public static void SetDcNetEnabled(bool enabled) => DreamcastNetworkSession.UseDcNet = enabled;

    public static void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer, IPAddress? localAddress,
        string macAddress, string switchName, bool useBba, EmulationNetworks.ConnectionMode? mode = null)
    {
        PhysicalAddress? address = null;
        if (!string.IsNullOrWhiteSpace(macAddress) && !PhysicalAddress.TryParse(macAddress, out address))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureDcNetMessage21, nameof(macAddress));
        if (mode == EmulationNetworks.ConnectionMode.Disconnected)
        {
            DreamcastNetwork.ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
            setNetworkState(false);
            return;
        }
        if (useBba && !string.IsNullOrWhiteSpace(switchName))
        {
            string name = switchName.Trim();
            if (mode == EmulationNetworks.ConnectionMode.Internal)
                EmulationNetworks.Shared.OpenConnectionAsync(mode.Value, name).GetAwaiter().GetResult();
            address ??= EthernetSwitch.CreateMacAddress();
            DreamcastNetwork.ConfigureBroadbandMacAddress(address.GetAddressBytes());
            _switchName = name;
            var ethernetSwitch = EmulationNetworks.Shared.GetOrCreateSwitch(name);
            _switchTransport = new DreamcastSwitchTransport(ethernetSwitch, address, setNetworkState);
            DreamcastNetwork.BindTransport(_switchTransport);
            return;
        }
        DreamcastNetwork.ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
        DreamcastNetworkSession.Configure(() => new DcNetService(setNetworkState, readServer(), localAddress),
            () => PicoTcpBackend.Create(setNetworkState, static () => DreamcastNetworkSession.GameId,
                static () => DreamcastNetwork.BroadbandAdapterEnabled, localAddress, DreamcastNetwork.TryReceiveBroadbandFrame)
                ?? throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureDcNetMessage22));
        DreamcastNetwork.BindTransport(new SelectedNetworkSession());
    }

    public static void Release()
    {
        try { _switchTransport?.Dispose(); }
        finally
        {
            _switchTransport = null;
            _switchName = null;
            try
            {
                var services = _switchServices;
                _switchServices = null;
                _forwardProfiles = null;
                var bridge = _switchBridge;
                _switchBridge = null;
                _bridgeIpv4 = null;
                _bridgeDhcp = false;
                try { services?.Dispose(); }
                finally
                {
                    if (bridge is not null)
                        bridge.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
            }
            finally
            {
                try { DreamcastNetworkSession.Configure(null, null); }
                finally
                {
                    DreamcastNetwork.BindTransport(null);
                    DreamcastNetwork.ConfigureBroadbandMacAddress([]);
                }
            }
        }
    }

    public static void Poll()
    {
        if (_switchName is not { } name)
            return;
        EmulationNetworks.Shared.Poll(name);
        _switchTransport?.Poll();
    }

    public static void ConfigureIpv4(string serverCidr, string firstAddress, string lastAddress, string dnsAddress, string gatewayCidr, string forwards,
        IPAddress? hostAddress, string? gameId, string reservationText)
    {
        if (_switchName is not { } name)
            return;
        var (gateway, gatewayPrefix) = ReadCidr(gatewayCidr);
        var (server, serverPrefix) = ReadCidr(serverCidr);
        var reservations = DhcpReservationParser.Parse(reservationText);
        if (reservations.Count != 0 && server is null)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message23, nameof(reservationText));
        var rules = NatPortForwardParser.Parse(forwards, gameId);
        if (rules.Count != 0 && gateway is null)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message24, nameof(forwards));
        if ((server ?? gateway) is not { } subnet)
            return;
        if (server is not null && gateway is not null && (serverPrefix != gatewayPrefix || server.Equals(gateway)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message25);
        IPAddress? first = null, last = null;
        if (server is not null && (!IPAddress.TryParse(firstAddress, out first) || !IPAddress.TryParse(lastAddress, out last)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message26);
        IPAddress? dns = null;
        if (server is not null && !string.IsNullOrWhiteSpace(dnsAddress) && !IPAddress.TryParse(dnsAddress, out dns))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureIpv4Message27, nameof(dnsAddress));
        var configuration = new Ipv4Configuration(subnet, server is not null ? serverPrefix : gatewayPrefix, gateway, first, last, dns);
        _switchServices = EmulationNetworks.Shared.AttachServices(name, configuration, server, rules, hostAddress, reservations);
        _forwardProfiles = forwards;
    }

    public static void UpdateForwardProfile(string? gameId)
    {
        if (_switchServices is { } services && !string.IsNullOrWhiteSpace(_forwardProfiles))
            services.ReplaceForwards(NatPortForwardParser.Parse(_forwardProfiles, gameId));
    }

    public static void ConfigureBridge(string adapterId, string ipv4, string gateway, bool useDhcp)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureBridgeMessage28);
        var settings = useDhcp ? null : ParseBridgeIpv4(ipv4, gateway);
        _switchBridge = EmulationNetworks.Shared.OpenBridgeAsync(name, adapterId).AsTask().GetAwaiter().GetResult();
        _bridgeIpv4 = settings;
        _bridgeDhcp = useDhcp;
    }

    internal static (uint Address, uint Mask, uint Broadcast, uint Gateway)? ParseBridgeIpv4(string ipv4, string gateway)
    {
        var (address, prefix) = ReadCidr(ipv4);
        IPAddress? router = null;
        if (!string.IsNullOrWhiteSpace(gateway) && (address is null || !IPAddress.TryParse(gateway, out router)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ParseBridgeIpv4Message29, nameof(gateway));
        if (address is null)
            return null;
        var subnet = new Ipv4Configuration(address, prefix, router);
        if (!subnet.IsHostAddress(address) || address.GetAddressBytes()[0] >= 224 || address.Equals(router))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ParseBridgeIpv4Message30, nameof(ipv4));

        uint host = ReadIpv4(address);
        uint mask = ReadIpv4(subnet.Mask);
        return (host, mask, host | ~mask, router is null ? 0 : ReadIpv4(router));
    }

    private static uint ReadIpv4(IPAddress address) => BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());

    public static void WriteBridgeIpv4()
    {
        bool stored = _bridgeDhcp ? DreamcastReios.WriteBroadbandDhcp() :
            _bridgeIpv4 is not { } config || DreamcastReios.WriteBroadbandIpv4(config.Address, config.Mask, config.Broadcast, config.Gateway);
        if (!stored)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.WriteBridgeIpv4Message31);
    }

    public static void ConfigureTcpTunnel(string peer, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureTcpTunnelMessage32);
        if (!IPEndPoint.TryParse(peer, out var endpoint) || endpoint.Port == 0)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureTcpTunnelMessage33, nameof(peer));

        _switchBridge = EmulationNetworks.Shared.OpenTcpTunnelAsync(name, endpoint, cancellationToken)
            .AsTask().GetAwaiter().GetResult();
    }

    public static void ConfigureUdpTunnel(string local, string peer, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureUdpTunnelMessage34);
        if (!IPEndPoint.TryParse(local, out var localEndpoint) || localEndpoint.Port == 0)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureUdpTunnelMessage35, nameof(local));
        if (!IPEndPoint.TryParse(peer, out var peerEndpoint) || peerEndpoint.Port == 0)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureUdpTunnelMessage36, nameof(peer));

        _switchBridge = EmulationNetworks.Shared.OpenUdpTunnelAsync(name, localEndpoint, peerEndpoint, cancellationToken)
            .AsTask().GetAwaiter().GetResult();
    }

    public static void ConfigureTcpListener(string address, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureTcpTunnelMessage32);
        if (!IPEndPoint.TryParse(address, out var endpoint) || endpoint.Port == 0)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureTcpListenerMessage37, nameof(address));

        var listener = new TcpListener(endpoint);
        var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bool listening = false;
        try
        {
            listener.Start(1);
            _switchBridge = new TcpListenerConnection(stop, AcceptConnectionAsync(name, listener, stop.Token));
            listening = true;
        }
        finally
        {
            if (!listening)
            {
                try { listener.Stop(); }
                finally { stop.Dispose(); }
            }
        }
    }

    private static async Task<IAsyncDisposable> AcceptConnectionAsync(string name, TcpListener listener, CancellationToken token)
    {
        try
        {
            return await EmulationNetworks.Shared.AcceptTcpTunnelAsync(name, listener, token).ConfigureAwait(false);
        }
        finally
        {
            listener.Stop();
        }
    }

    private sealed class TcpListenerConnection(CancellationTokenSource stop, Task<IAsyncDisposable> connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                stop.Cancel();
                var tunnel = await connection.ConfigureAwait(false);
                await tunnel.DisposeAsync().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
            }
            finally
            {
                stop.Dispose();
            }
        }
    }

    private static (IPAddress? Address, int Prefix) ReadCidr(string cidr)
    {
        if (string.IsNullOrWhiteSpace(cidr))
            return (null, 0);
        int separator = cidr.IndexOf('/');
        if (separator <= 0 || !IPAddress.TryParse(cidr.AsSpan(0, separator), out var address)
            || !int.TryParse(cidr.AsSpan(separator + 1), out int prefix))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ReadCidrMessage38, nameof(cidr));
        return (address, prefix);
    }

    public static void ResetBroadbandAdapter(bool hard) => Broadband.Reset(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => Broadband.Serialize(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => Broadband.Deserialize(reader, version);
    public static void SerializeModem(BinaryWriter writer) => Modem.CaptureContext(writer);
    public static void DeserializeModem(BinaryReader reader) => Modem.RestoreContext(reader);

    private sealed class SelectedNetworkSession : INetworkSession
    {
        public bool Start() => DreamcastNetworkSession.Start();
        public void Stop() => DreamcastNetworkSession.Stop();
        public void WriteModem(byte value) => DreamcastNetworkSession.WriteModem(value);
        public int ReadModem() => DreamcastNetworkSession.ReadModem();
        public int ModemAvailable() => DreamcastNetworkSession.ModemAvailable();
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame) => DreamcastNetworkSession.ReceiveEthernetFrame(frame);
        public void Dispose() => Release();
    }
}

internal sealed partial class DreamcastEmulator
{
    internal partial void SetNetworkState(bool online)
    {
        if (TryRunOnExecutionOwner(() => SetNetworkState(online))) return;
        if (DreamcastSettings.Network.Online != online)
        {
            DreamcastSettings.Network.Online = online;
            Debug.WriteLine($"Network state {(online ? 1 : 0)}");
            ConfigureOnlineSession(online);
            DreamcastEvents.Broadcast(DreamcastEvent.Network);
        }
        DreamcastSettings.Input.FastForwardMode &= !online;
    }
}
