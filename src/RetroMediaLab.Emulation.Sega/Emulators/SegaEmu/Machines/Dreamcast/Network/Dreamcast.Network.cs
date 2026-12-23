using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Network.DcNet;
using System.Diagnostics;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network;
using RetroMediaLab.Network.Backends.PicoTcp;
using RetroMediaLab.Network.Configuration;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastNetwork
{
    private readonly DreamcastEmulator _owner;
    private readonly DreamcastNetworkSession _session;
    private readonly Hardware.Bba.Bba Broadband;
    internal DreamcastNetwork(DreamcastEmulator owner)
    {
        _owner = owner;
        _session = new DreamcastNetworkSession(owner.Settings);
        Broadband = new(new Hardware.Bba.BbaHostBinding(owner, this));
        Modem = new(new Hardware.Modem.DreamcastModemHost(owner, this));
    }

    internal Hardware.Modem.DreamcastModem Modem { get; private set; }
    internal void ConfigureModemRevision(RetroMediaLab.Chips.Network.Rockwell.R6785.R6785Revision revision)
    {
        if (Modem.Chip.Revision == revision)
            return;
        Modem.Dispose();
        Modem = new(new Hardware.Modem.DreamcastModemHost(_owner, this), revision);
    }
    internal INetworkSession? Transport { get; private set; }
    internal Action<bool>? PciInterruptChanged { get; set; }
    internal Action<bool>? ExpansionInterruptChanged { get; set; }
    internal bool BroadbandAdapterEnabled { get; set; }
    private void BindTransport(INetworkSession? transport) => Transport = transport;
    internal void ConfigureBroadbandMacAddress(ReadOnlySpan<byte> address) => Broadband.ConfigureMacAddress(address);
    internal int TryReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => Broadband.ReceiveFrame(frame);
    internal void ReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => Broadband.ReceiveFrame(frame);
    internal uint ReadBroadbandMemory(uint address, uint size) => Broadband.ReadMem(address, size);
    internal void WriteBroadbandMemory(uint address, uint data, uint size) => Broadband.WriteMem(address, data, size);
    internal void TerminateBroadbandAdapter() => Broadband.Term();

    private DreamcastSwitchTransport? _switchTransport;
    private string? _switchName;
    private EmulationNetworks.ServicesConnection? _switchServices;
    private string? _forwardProfiles;
    private IAsyncDisposable? _switchBridge;
    private (uint Address, uint Mask, uint Broadcast, uint Gateway)? _bridgeIpv4;
    private bool _bridgeDhcp;
    public void SetBroadbandAdapterEnabled(bool enabled) => BroadbandAdapterEnabled = enabled;
    public void SetDcNetEnabled(bool enabled) => _session.UseDcNet = enabled;

    public void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer, IPAddress? localAddress,
        string macAddress, string switchName, bool useBba, EmulationNetworks.ConnectionMode? mode = null)
    {
        PhysicalAddress? address = null;
        if (!string.IsNullOrWhiteSpace(macAddress) && !PhysicalAddress.TryParse(macAddress, out address))
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureDcNetMessage21, nameof(macAddress));
        if (mode == EmulationNetworks.ConnectionMode.Disconnected)
        {
            ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
            setNetworkState(false);
            return;
        }
        if (useBba && !string.IsNullOrWhiteSpace(switchName))
        {
            string name = switchName.Trim();
            if (mode == EmulationNetworks.ConnectionMode.Internal)
                EmulationNetworks.Shared.OpenConnectionAsync(mode.Value, name).GetAwaiter().GetResult();
            address ??= EthernetSwitch.CreateMacAddress();
            ConfigureBroadbandMacAddress(address.GetAddressBytes());
            _switchName = name;
            var ethernetSwitch = EmulationNetworks.Shared.GetOrCreateSwitch(name);
            _switchTransport = new DreamcastSwitchTransport(ethernetSwitch, address, setNetworkState, this);
            BindTransport(_switchTransport);
            return;
        }
        ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
        _session.Configure(() => new DcNetService(setNetworkState, () => _session.GameId, this, readServer(), localAddress),
            () => PicoTcpBackend.Create(setNetworkState, () => _session.GameId,
                () => BroadbandAdapterEnabled, localAddress, TryReceiveBroadbandFrame)
                ?? throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureDcNetMessage22));
        BindTransport(new SelectedNetworkSession(_session, Release));
    }

    public void Release()
    {
        Exception? failure = null;
        void Cleanup(Action action)
        {
            try { action(); }
            catch (Exception exception)
            {
                failure = failure is null ? exception : new AggregateException(failure, exception);
            }
        }

        try { Cleanup(() => _switchTransport?.Dispose()); }
        finally
        {
            _switchTransport = null;
            _switchName = null;
            var services = _switchServices;
            _switchServices = null;
            _forwardProfiles = null;
            var bridge = _switchBridge;
            _switchBridge = null;
            _bridgeIpv4 = null;
            _bridgeDhcp = false;
            try { Cleanup(() => services?.Dispose()); }
            finally
            {
                try
                {
                    if (bridge is not null)
                        Cleanup(() => bridge.DisposeAsync().AsTask().GetAwaiter().GetResult());
                }
                finally
                {
                    try { Cleanup(() => _session.Configure(null, null)); }
                    finally
                    {
                        BindTransport(null);
                        Cleanup(() => ConfigureBroadbandMacAddress([]));
                    }
                }
            }
        }
        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    public void Poll()
    {
        if (_switchName is not { } name)
            return;
        EmulationNetworks.Shared.Poll(name);
        _switchTransport?.Poll();
    }

    public void ConfigureIpv4(string serverCidr, string firstAddress, string lastAddress, string dnsAddress, string gatewayCidr, string forwards,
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

    public void UpdateForwardProfile(string? gameId)
    {
        if (_switchServices is { } services && !string.IsNullOrWhiteSpace(_forwardProfiles))
            services.ReplaceForwards(NatPortForwardParser.Parse(_forwardProfiles, gameId));
    }

    public void ConfigureBridge(string adapterId, string ipv4, string gateway, bool useDhcp)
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

    public void WriteBridgeIpv4()
    {
        bool stored = _bridgeDhcp ? _owner.Reios.WriteBroadbandDhcp() :
            _bridgeIpv4 is not { } config || _owner.Reios.WriteBroadbandIpv4(config.Address, config.Mask, config.Broadcast, config.Gateway);
        if (!stored)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.WriteBridgeIpv4Message31);
    }

    public void ConfigureTcpTunnel(string peer, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException(DreamcastNetworkDiagnostics.ConfigureTcpTunnelMessage32);
        if (!IPEndPoint.TryParse(peer, out var endpoint) || endpoint.Port == 0)
            throw new ArgumentException(DreamcastNetworkDiagnostics.ConfigureTcpTunnelMessage33, nameof(peer));

        _switchBridge = EmulationNetworks.Shared.OpenTcpTunnelAsync(name, endpoint, cancellationToken)
            .AsTask().GetAwaiter().GetResult();
    }

    public void ConfigureUdpTunnel(string local, string peer, CancellationToken cancellationToken)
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

    public void ConfigureTcpListener(string address, CancellationToken cancellationToken)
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

    private async Task<IAsyncDisposable> AcceptConnectionAsync(string name, TcpListener listener, CancellationToken token)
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

    public void ResetBroadbandAdapter(bool hard) => Broadband.Reset(hard);
    public void SerializeBroadbandAdapter(BinaryWriter writer) => Broadband.Serialize(writer);
    public void DeserializeBroadbandAdapter(BinaryReader reader) => Broadband.Deserialize(reader);
    public void SerializeModem(BinaryWriter writer) => Modem.CaptureContext(writer);
    public void DeserializeModem(BinaryReader reader) => Modem.RestoreContext(reader);

    private sealed class SelectedNetworkSession(DreamcastNetworkSession session, Action dispose) : INetworkSession
    {
        public bool Start() => session.Start();
        public void Stop() => session.Stop();
        public void WriteModem(byte value) => session.WriteModem(value);
        public int ReadModem() => session.ReadModem();
        public int ModemAvailable() => session.ModemAvailable();
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame) => session.ReceiveEthernetFrame(frame);
        public void Dispose() => dispose();
    }
}

internal sealed partial class DreamcastEmulator
{
    internal void SetNetworkState(bool online)
    {
        if (TryRunOnExecutionOwner(() => SetNetworkState(online))) return;
        if (Settings.Network.Online != online)
        {
            Settings.Network.Online = online;
            Debug.WriteLine(ExceptionText.Get(CoreErrorResourceKeys.NetworkOnlineState, online ? 1 : 0));
            ConfigureOnlineSession(online);
            Events.Broadcast(DreamcastEvent.Network);
        }
        Settings.Input.FastForwardMode &= !online;
    }
}
