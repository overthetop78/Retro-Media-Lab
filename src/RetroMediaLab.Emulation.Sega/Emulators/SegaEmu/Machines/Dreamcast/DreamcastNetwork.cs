using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Network;
using RetroMediaLab.Network.Backends.PicoTcp;
using RetroMediaLab.Network.Configuration;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetwork
{
    private static DreamcastSwitchTransport? _switchTransport;
    private static string? _switchName;
    private static IDisposable? _switchServices;
    private static IAsyncDisposable? _switchBridge;
    public static void SetBroadbandAdapterEnabled(bool enabled) => ModemBbaPort.BroadbandAdapterEnabled = enabled;
    public static void SetDcNetEnabled(bool enabled) => ModemBbaNetwork.UseDcNet = enabled;

    public static void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer, IPAddress? localAddress,
        string macAddress, string switchName, bool useBba)
    {
        PhysicalAddress? address = null;
        if (!string.IsNullOrWhiteSpace(macAddress) && !PhysicalAddress.TryParse(macAddress, out address))
            throw new ArgumentException("Invalid Ethernet MAC address.", nameof(macAddress));
        if (useBba && !string.IsNullOrWhiteSpace(switchName))
        {
            address ??= EthernetSwitch.CreateMacAddress();
            ModemBbaPort.ConfigureBroadbandMacAddress(address.GetAddressBytes());
            _switchName = switchName.Trim();
            var ethernetSwitch = EmulationNetworks.Shared.GetOrCreateSwitch(_switchName);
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
                var bridge = _switchBridge;
                _switchBridge = null;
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
        IPAddress? hostAddress)
    {
        if (_switchName is not { } name)
            return;
        var (gateway, gatewayPrefix) = ReadCidr(gatewayCidr);
        var (server, serverPrefix) = ReadCidr(serverCidr);
        var rules = NatPortForwardParser.Parse(forwards);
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
        _switchServices = EmulationNetworks.Shared.AttachServices(name, configuration, server, rules, hostAddress);
    }

    public static void ConfigureBridge(string adapterId)
    {
        if (_switchName is not { } name)
            throw new InvalidOperationException("An Ethernet switch is required for the bridge.");
        _switchBridge = EmulationNetworks.Shared.OpenBridgeAsync(name, adapterId).AsTask().GetAwaiter().GetResult();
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
