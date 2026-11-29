using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using RetroMediaLab.Network.Backends.PicoTcp;
using RetroMediaLab.Network.Configuration;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Platform.Linux;
using RetroMediaLab.Network.Platform.Windows;

namespace RetroMediaLab.Network;

public sealed class EmulationNetworks
{
    public static EmulationNetworks Shared { get; } = new();

    private readonly object _gate = new();
    private readonly Dictionary<string, EthernetSwitch> _switches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DhcpServer> _dhcpServers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PicoTcpGateway> _gateways = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SwitchServices> _services = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _bridgedSwitches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SharedBridge> _physicalBridges = new(StringComparer.OrdinalIgnoreCase);

    public sealed record BridgeAdapter(string Id, string Name);

    public static IReadOnlyList<BridgeAdapter> ListBridgeAdapters()
    {
        if (OperatingSystem.IsWindows())
            return TapWindowsAdapters.List().Select(adapter => new BridgeAdapter(adapter.Id.ToString("D"), adapter.Name)).ToArray();
        if (!OperatingSystem.IsLinux() || !File.Exists("/dev/net/tun") || !Directory.Exists("/sys/class/net"))
            return [];

        var adapters = new List<BridgeAdapter>();
        foreach (string directory in Directory.EnumerateDirectories("/sys/class/net"))
        {
            string flags;
            try
            {
                flags = File.ReadAllText(Path.Combine(directory, "tun_flags")).Trim();
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            if (flags.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && uint.TryParse(flags.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value)
                && (value & 2) != 0)
            {
                string name = Path.GetFileName(directory);
                adapters.Add(new BridgeAdapter(name, name));
            }
        }
        return adapters.OrderBy(adapter => adapter.Name, StringComparer.Ordinal).ToArray();
    }

    public async ValueTask<IAsyncDisposable> OpenBridgeAsync(string switchName, string adapterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(switchName);
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterId);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        IEthernetUplink? uplink = null;
        bool attached = false;
        try
        {
            lock (_gate)
            {
                if (_physicalBridges.TryGetValue(switchName, out var current))
                {
                    if (current.Users == 0 || !current.AdapterId.Equals(adapterId, comparison))
                        throw new InvalidOperationException("The switch already has a different or closing Ethernet bridge.");
                    current.Users++;
                    return new SharedBridgeLease(this, switchName);
                }
                if (_physicalBridges.Values.Any(bridge => bridge.AdapterId.Equals(adapterId, comparison)))
                    throw new InvalidOperationException("The Ethernet adapter is already assigned to another switch.");

                EnsureBridgeAllowed(switchName);
                if (!ListBridgeAdapters().Any(adapter => adapter.Id.Equals(adapterId, comparison)))
                    throw new InvalidOperationException("The selected Ethernet adapter is unavailable.");
                if (OperatingSystem.IsWindows())
                    uplink = new TapWindowsEthernetUplink(Guid.Parse(adapterId));
                else if (OperatingSystem.IsLinux())
                    uplink = new TapLinuxEthernetUplink(adapterId);
                else
                    throw new PlatformNotSupportedException();

                var connection = AttachBridge(switchName, uplink, ownedUplink: uplink);
                _physicalBridges.Add(switchName, new SharedBridge(adapterId, connection));
                attached = true;
                return new SharedBridgeLease(this, switchName);
            }
        }
        finally
        {
            if (!attached && uplink is not null)
                await uplink.DisposeAsync().ConfigureAwait(false);
        }
    }

    private sealed class SharedBridge(string adapterId, IAsyncDisposable connection)
    {
        public string AdapterId { get; } = adapterId;
        public IAsyncDisposable Connection { get; } = connection;
        public int Users { get; set; } = 1;
    }

    private sealed class SharedBridgeLease(EmulationNetworks owner, string name) : IAsyncDisposable
    {
        private readonly object _gate = new();
        private Task? _stop;

        public ValueTask DisposeAsync()
        {
            lock (_gate)
                return new ValueTask(_stop ??= owner.ReleaseBridgeAsync(name));
        }
    }

    private async Task ReleaseBridgeAsync(string switchName)
    {
        SharedBridge bridge;
        lock (_gate)
        {
            bridge = _physicalBridges[switchName];
            if (--bridge.Users != 0)
                return;
        }
        try
        {
            await bridge.Connection.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
                _physicalBridges.Remove(switchName);
        }
    }

    public IAsyncDisposable AttachBridge(string switchName, IEthernetUplink uplink) =>
        AttachBridge(switchName, uplink, ownedUplink: null);

    private IAsyncDisposable AttachBridge(string switchName, IEthernetUplink uplink, IEthernetUplink? ownedUplink)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(switchName);
        ArgumentNullException.ThrowIfNull(uplink);
        lock (_gate)
        {
            EnsureBridgeAllowed(switchName);

            var bridge = new EthernetBridge(GetOrCreateSwitch(switchName), uplink);
            _bridgedSwitches.Add(switchName);
            return new BridgeConnection(this, switchName, bridge, ownedUplink);
        }
    }

    private void EnsureBridgeAllowed(string switchName)
    {
        EnsureLocalServicesAllowed(switchName);
        if (_services.ContainsKey(switchName) || _dhcpServers.ContainsKey(switchName) || _gateways.ContainsKey(switchName))
            throw new InvalidOperationException("Stop the internal IPv4 services before attaching a bridge.");
    }

    private sealed class BridgeConnection(EmulationNetworks owner, string name, EthernetBridge bridge,
        IEthernetUplink? ownedUplink) : IAsyncDisposable
    {
        private readonly object _gate = new();
        private Task? _stop;

        public ValueTask DisposeAsync()
        {
            lock (_gate)
                return new ValueTask(_stop ??= StopAsync());
        }

        private async Task StopAsync()
        {
            try
            {
                await bridge.DisposeAsync().ConfigureAwait(false);
            }
            finally
            {
                try
                {
                    if (ownedUplink is not null)
                        await ownedUplink.DisposeAsync().ConfigureAwait(false);
                }
                finally
                {
                    lock (owner._gate)
                        owner._bridgedSwitches.Remove(name);
                }
            }
        }
    }

    private void EnsureLocalServicesAllowed(string switchName)
    {
        if (_bridgedSwitches.Contains(switchName))
            throw new InvalidOperationException("The switch already has an external Ethernet bridge.");
    }

    private sealed class SwitchServices(Ipv4Configuration configuration, IPAddress? dhcpServer, IReadOnlyList<NatPortForward> forwards, IPAddress? hostAddress)
    {
        internal Ipv4Configuration Configuration { get; } = configuration;
        internal IPAddress? DhcpServer { get; } = dhcpServer;
        internal IReadOnlyList<NatPortForward> Forwards { get; } = forwards;
        internal IPAddress? HostAddress { get; } = hostAddress;
        internal int Users { get; set; } = 1;
    }

    public IDisposable AttachServices(string switchName, Ipv4Configuration configuration, IPAddress? dhcpServer,
        IReadOnlyList<NatPortForward>? forwards = null, IPAddress? hostAddress = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(switchName);
        NatPortForward[] rules = forwards?.ToArray() ?? [];
        if (rules.Length != 0 && configuration.Gateway is null)
            throw new ArgumentException("Port forwarding requires an Internet gateway.", nameof(forwards));
        if (configuration.Gateway is null)
            hostAddress = null;
        lock (_gate)
        {
            EnsureLocalServicesAllowed(switchName);
            if (_services.TryGetValue(switchName, out var current))
            {
                if (current.Configuration != configuration || !Equals(current.DhcpServer, dhcpServer)
                    || !current.Forwards.SequenceEqual(rules) || !Equals(current.HostAddress, hostAddress))
                    throw new InvalidOperationException("Other interfaces are using a different IPv4 configuration for this switch.");
                current.Users++;
                return new ServicesConnection(this, switchName);
            }

            if (_dhcpServers.ContainsKey(switchName) || _gateways.ContainsKey(switchName))
                throw new InvalidOperationException("The switch already has configured IPv4 services.");
            bool attached = false;
            try
            {
                if (dhcpServer is not null)
                    ConfigureDhcp(switchName, configuration, dhcpServer);
                if (configuration.Gateway is not null)
                    ConfigureInternetGateway(switchName, configuration, rules, hostAddress);
                _services.Add(switchName, new SwitchServices(configuration, dhcpServer, rules, hostAddress));
                attached = true;
                return new ServicesConnection(this, switchName);
            }
            finally
            {
                if (!attached)
                    StopServices(switchName);
            }
        }
    }

    private sealed class ServicesConnection(EmulationNetworks owner, string name) : IDisposable
    {
        private EmulationNetworks? _owner = owner;
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.DetachServices(name);
    }

    private void DetachServices(string switchName)
    {
        lock (_gate)
        {
            var current = _services[switchName];
            if (--current.Users != 0)
                return;
            _services.Remove(switchName);
            StopServices(switchName);
        }
    }

    private void StopServices(string switchName)
    {
        try { DisableInternetGateway(switchName); }
        finally { DisableDhcp(switchName); }
    }

    public EthernetSwitch GetOrCreateSwitch(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_gate)
        {
            if (!_switches.TryGetValue(name, out EthernetSwitch? ethernetSwitch))
            {
                ethernetSwitch = new EthernetSwitch();
                _switches.Add(name, ethernetSwitch);
            }
            return ethernetSwitch;
        }
    }

    public void ConfigureDhcp(string switchName, Ipv4Configuration configuration, IPAddress serverAddress,
        IReadOnlyDictionary<PhysicalAddress, IPAddress>? reservations = null)
    {
        lock (_gate)
        {
            EnsureLocalServicesAllowed(switchName);
            if (_gateways.TryGetValue(switchName, out var gateway))
                ValidateGateway(configuration, serverAddress, gateway.Configuration);
            if (reservations is null && _dhcpServers.TryGetValue(switchName, out var current)
                && current.Matches(configuration, serverAddress))
                return;
            var ethernetSwitch = GetOrCreateSwitch(switchName);
            var replacement = new DhcpServer(ethernetSwitch, configuration, serverAddress, EthernetSwitch.CreateMacAddress(), reservations);
            try
            {
                if (_dhcpServers.Remove(switchName, out var previous))
                    previous.Dispose();
                _dhcpServers.Add(switchName, replacement);
            }
            catch
            {
                replacement.Dispose();
                throw;
            }
        }
    }

    public void DisableDhcp(string switchName)
    {
        lock (_gate)
            if (_dhcpServers.Remove(switchName, out var server))
                server.Dispose();
    }

    public void Poll(string switchName)
    {
        lock (_gate)
        {
            if (_dhcpServers.TryGetValue(switchName, out var server))
                server.Poll();
            if (_gateways.TryGetValue(switchName, out var gateway))
                gateway.Poll();
        }
    }

    public void ConfigureInternetGateway(string switchName, Ipv4Configuration configuration) =>
        ConfigureInternetGateway(switchName, configuration, []);

    public void ConfigureInternetGateway(string switchName, Ipv4Configuration configuration, IReadOnlyList<NatPortForward> forwards,
        IPAddress? hostAddress = null)
    {
        if (hostAddress is { AddressFamily: not AddressFamily.InterNetwork })
            throw new ArgumentException("The host interface must have an IPv4 address.", nameof(hostAddress));
        lock (_gate)
        {
            EnsureLocalServicesAllowed(switchName);
            if (_dhcpServers.TryGetValue(switchName, out var server))
                ValidateGateway(server.Configuration, server.ServerAddress, configuration);
            if (_gateways.TryGetValue(switchName, out var current))
            {
                if (current.Configuration == configuration && current.Forwards.SequenceEqual(forwards)
                    && Equals(current.HostAddress, hostAddress))
                    return;
                if (current.Forwards.Count != 0 || forwards.Count != 0)
                    throw new InvalidOperationException("Stop the gateway before changing its port forwarding configuration.");
            }
            ValidatePortForwards(configuration, forwards);

            var ethernetSwitch = GetOrCreateSwitch(switchName);
            var replacement = new PicoTcpGateway(ethernetSwitch, configuration, hostAddress, forwards);
            try
            {
                if (_gateways.Remove(switchName, out var previous))
                    previous.Dispose();
                _gateways.Add(switchName, replacement);
            }
            catch
            {
                replacement.Dispose();
                throw;
            }
        }
    }

    private void ValidatePortForwards(Ipv4Configuration configuration, IReadOnlyList<NatPortForward> forwards)
    {
        for (int index = 0; index < forwards.Count; index++)
        {
            var rule = forwards[index];
            if (!configuration.IsHostAddress(rule.GuestAddress) || rule.GuestAddress.Equals(configuration.Gateway))
                throw new ArgumentException("The forwarding destination must be an address on the guest subnet.", nameof(forwards));
            if (_gateways.Values.Any(gateway => gateway.Forwards.Any(rule.ConflictsWith)))
                throw new ArgumentException("The host port is already forwarded by another gateway.", nameof(forwards));
            for (int otherIndex = 0; otherIndex < index; otherIndex++)
            {
                var other = forwards[otherIndex];
                if (rule.ConflictsWith(other))
                    throw new ArgumentException("Host port forwarding rules overlap.", nameof(forwards));
                if ((rule.Protocols & other.Protocols & NatTransportProtocol.Udp) != 0
                    && rule.GuestAddress.Equals(other.GuestAddress)
                    && rule.GuestFirst <= other.GuestLast && other.GuestFirst <= rule.GuestLast)
                    throw new ArgumentException("A guest UDP endpoint can only use one host port.", nameof(forwards));
            }
        }
    }

    public void DisableInternetGateway(string switchName)
    {
        lock (_gate)
            if (_gateways.Remove(switchName, out var gateway))
                gateway.Dispose();
    }

    private static void ValidateGateway(Ipv4Configuration dhcp, IPAddress serverAddress, Ipv4Configuration gateway)
    {
        if (!dhcp.Network.Equals(gateway.Network) || dhcp.PrefixLength != gateway.PrefixLength ||
            gateway.Gateway is null || gateway.Gateway.Equals(serverAddress) ||
            !gateway.Gateway.Equals(dhcp.Gateway))
            throw new ArgumentException("DHCP and the Internet gateway must share the subnet and gateway address. The DHCP server must have a separate address.");
    }
}
