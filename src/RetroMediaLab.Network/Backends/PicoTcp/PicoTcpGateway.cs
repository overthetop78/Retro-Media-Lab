using System.Net;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Configuration;

namespace RetroMediaLab.Network.Backends.PicoTcp;

internal sealed class PicoTcpGateway : IDisposable
{
    private const int PollFrameLimit = 64;
    private readonly EthernetSwitch.Port _port;
    private readonly INetworkSession _session;
    internal Ipv4Configuration Configuration { get; }
    internal IPAddress? HostAddress { get; }
    internal IReadOnlyList<NatPortForward> Forwards { get; }

    internal PicoTcpGateway(EthernetSwitch ethernetSwitch, Ipv4Configuration configuration, IPAddress? localAddress = null,
        IReadOnlyList<NatPortForward>? forwards = null)
    {
        ArgumentNullException.ThrowIfNull(configuration.Gateway);
        Configuration = configuration;
        HostAddress = localAddress;
        Forwards = forwards?.ToArray() ?? [];
        var mac = EthernetSwitch.CreateMacAddress();
        _port = ethernetSwitch.Connect(mac);
        INetworkSession? session = null;
        bool started = false;
        try
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
#if PICO_SUPPORT_ETH && PICO_SUPPORT_IPV4 && PICO_SUPPORT_TCP && !PICO_SUPPORT_IPV6 && !PICO_SUPPORT_DNS_CLIENT
            session = PicoTcpService.Create(static _ => { }, static () => string.Empty, static () => true,
                localAddress, SendFrame, configuration, mac.GetAddressBytes(), Forwards, ready);
#endif
            _session = session ?? throw new PlatformNotSupportedException("PicoTCP Ethernet NAT is unavailable.");
            if (!_session.Start())
                throw new InvalidOperationException("PicoTCP Ethernet NAT did not start.");
            ready.Task.GetAwaiter().GetResult();
            started = true;
        }
        finally
        {
            if (!started)
            {
                try { session?.Dispose(); }
                finally { _port.Dispose(); }
            }
        }
    }

    internal void Poll()
    {
        for (int i = 0; i < PollFrameLimit && _port.TryReceive(out var frame); i++)
            _session.ReceiveEthernetFrame(frame.Span);
    }

    private int SendFrame(ReadOnlySpan<byte> frame)
    {
        _port.Send(frame);
        return 1;
    }

    public void Dispose()
    {
        try { _session.Dispose(); }
        finally { _port.Dispose(); }
    }
}
