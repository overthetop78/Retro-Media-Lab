using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Network;
using RetroMediaLab.Network.Backends.PicoTcp;
using RetroMediaLab.Network.Configuration;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetwork
{
    private static readonly Hardware.Bba.Bba Broadband = new(ModemBbaPort.BroadbandHost);

    static DreamcastNetwork() => ModemBbaPort.BindBroadbandAdapter(Broadband);

    private static DreamcastSwitchTransport? _switchTransport;
    private static string? _switchName;
    private static EmulationNetworks.ServicesConnection? _switchServices;
    private static string? _forwardProfiles;
    private static IAsyncDisposable? _switchBridge;
    private static (uint Address, uint Mask, uint Broadcast, uint Gateway)? _bridgeIpv4;
    private static bool _bridgeDhcp;
    public static void SetBroadbandAdapterEnabled(bool enabled) => ModemBbaPort.BroadbandAdapterEnabled = enabled;
    public static void SetDcNetEnabled(bool enabled) => ModemBbaNetwork.UseDcNet = enabled;

    public static void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer, IPAddress? localAddress,
        string macAddress, string switchName, bool useBba, EmulationNetworks.ConnectionMode? mode = null)
    {
        PhysicalAddress? address = null;
        if (!string.IsNullOrWhiteSpace(macAddress) && !PhysicalAddress.TryParse(macAddress, out address))
            throw new ArgumentException("Invalid Ethernet MAC address.", nameof(macAddress));
        if (mode == EmulationNetworks.ConnectionMode.Disconnected)
        {
            ModemBbaPort.ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
            setNetworkState(false);
            return;
        }
        if (useBba && !string.IsNullOrWhiteSpace(switchName))
        {
            string name = switchName.Trim();
            if (mode == EmulationNetworks.ConnectionMode.Internal)
                EmulationNetworks.Shared.OpenConnectionAsync(mode.Value, name).GetAwaiter().GetResult();
            address ??= EthernetSwitch.CreateMacAddress();
            ModemBbaPort.ConfigureBroadbandMacAddress(address.GetAddressBytes());
            _switchName = name;
            var ethernetSwitch = EmulationNetworks.Shared.GetOrCreateSwitch(name);
            _switchTransport = new DreamcastSwitchTransport(ethernetSwitch, address, setNetworkState);
            ModemBbaPort.BindTransport(_switchTransport);
            return;
        }
        ModemBbaPort.ConfigureBroadbandMacAddress(address?.GetAddressBytes() ?? []);
        ModemBbaNetwork.Configure(() => new DcNetService(setNetworkState, readServer(), localAddress),
            () => new NetworkSessionAdapter(PicoTcpBackend.Create(setNetworkState, static () => ModemBbaNetwork.GameId,
                static () => ModemBbaPort.BroadbandAdapterEnabled, localAddress, ModemBbaPort.TryReceiveBroadbandFrame)
                ?? throw new InvalidOperationException("PicoTCP is not available in this build.")));
        ModemBbaPort.BindTransport(new Transport());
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
                try { ModemBbaNetwork.Configure(null, null); }
                finally
                {
                    ModemBbaPort.BindTransport(null);
                    ModemBbaPort.ConfigureBroadbandMacAddress([]);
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
            throw new ArgumentException("Reservations require an internal DHCP server.", nameof(reservationText));
        var rules = NatPortForwardParser.Parse(forwards, gameId);
        if (rules.Count != 0 && gateway is null)
            throw new ArgumentException("NAT port forwarding requires a gateway.", nameof(forwards));
        if ((server ?? gateway) is not { } subnet)
            return;
        if (server is not null && gateway is not null && (serverPrefix != gatewayPrefix || server.Equals(gateway)))
            throw new ArgumentException("DHCP and the Internet gateway require distinct addresses on the same subnet.");
        IPAddress? first = null, last = null;
        if (server is not null && (!IPAddress.TryParse(firstAddress, out first) || !IPAddress.TryParse(lastAddress, out last)))
            throw new ArgumentException("Invalid DHCP range.");
        IPAddress? dns = null;
        if (server is not null && !string.IsNullOrWhiteSpace(dnsAddress) && !IPAddress.TryParse(dnsAddress, out dns))
            throw new ArgumentException("Invalid DNS address.", nameof(dnsAddress));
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
            throw new InvalidOperationException("An Ethernet switch is required for the bridge.");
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
            throw new ArgumentException("A bridge gateway requires a static IPv4 address and an IPv4 gateway.", nameof(gateway));
        if (address is null)
            return null;
        var subnet = new Ipv4Configuration(address, prefix, router);
        if (!subnet.IsHostAddress(address) || address.GetAddressBytes()[0] >= 224 || address.Equals(router))
            throw new ArgumentException("The bridge IPv4 address must be a unicast host on the subnet.", nameof(ipv4));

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
            throw new InvalidOperationException("The Dreamcast firmware could not store its IPv4 configuration.");
    }

    public static void ConfigureTcpTunnel(string peer, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException("An Ethernet switch is required for the TCP tunnel.");
        if (!IPEndPoint.TryParse(peer, out var endpoint) || endpoint.Port == 0)
            throw new ArgumentException("Expected a TCP peer IP address and a nonzero port.", nameof(peer));

        _switchBridge = EmulationNetworks.Shared.OpenTcpTunnelAsync(name, endpoint, cancellationToken)
            .AsTask().GetAwaiter().GetResult();
    }

    public static void ConfigureUdpTunnel(string local, string peer, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException("An Ethernet switch is required for the UDP tunnel.");
        if (!IPEndPoint.TryParse(local, out var localEndpoint) || localEndpoint.Port == 0)
            throw new ArgumentException("Expected a local IP address and a nonzero UDP port.", nameof(local));
        if (!IPEndPoint.TryParse(peer, out var peerEndpoint) || peerEndpoint.Port == 0)
            throw new ArgumentException("Expected a peer IP address and a nonzero UDP port.", nameof(peer));

        _switchBridge = EmulationNetworks.Shared.OpenUdpTunnelAsync(name, localEndpoint, peerEndpoint, cancellationToken)
            .AsTask().GetAwaiter().GetResult();
    }

    public static void ConfigureTcpListener(string address, CancellationToken cancellationToken)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException("An Ethernet switch is required for the TCP tunnel.");
        if (!IPEndPoint.TryParse(address, out var endpoint) || endpoint.Port == 0)
            throw new ArgumentException("Expected a local IP address and a nonzero TCP port.", nameof(address));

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
            throw new ArgumentException("Expected an IPv4 address with a CIDR prefix.", nameof(cidr));
        return (address, prefix);
    }

    public static void ResetBroadbandAdapter(bool hard) => ModemBbaPort.ResetBroadbandAdapter(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => ModemBbaPort.SerializeBroadbandAdapter(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => ModemBbaPort.DeserializeBroadbandAdapter(reader, version);
    public static void SerializeModem(BinaryWriter writer) => ModemBbaPort.SerializeModem(writer);
    public static void DeserializeModem(BinaryReader reader, int version) => ModemBbaPort.DeserializeModem(reader, version);

    private sealed class NetworkSessionAdapter(INetworkSession session) : IModemBbaNetworkService
    {
        public bool Start() => session.Start();
        public void Stop() => session.Stop();
        public void WriteModem(byte value) => session.WriteModem(value);
        public int ReadModem() => session.ReadModem();
        public int ModemAvailable() => session.ModemAvailable();
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame) => session.ReceiveEthernetFrame(frame);
        public void Dispose() => session.Dispose();
    }

    private sealed class Transport : IModemBbaNetworkService
    {
        public bool Start() => ModemBbaNetwork.Start();
        public void Stop() => ModemBbaNetwork.Stop();
        public void WriteModem(byte value) => ModemBbaNetwork.WriteModem(value);
        public int ReadModem() => ModemBbaNetwork.ReadModem();
        public int ModemAvailable() => ModemBbaNetwork.ModemAvailable();
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame) => ModemBbaNetwork.ReceiveEthernetFrame(frame);
        public void Dispose() => Release();
    }
}
