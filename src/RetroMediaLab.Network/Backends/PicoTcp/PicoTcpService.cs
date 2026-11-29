using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Configuration;
using static RetroMediaLab.Network.Backends.PicoTcp.PicoAddressing;
using static RetroMediaLab.Network.Backends.PicoTcp.PicoSocketConstants;

namespace RetroMediaLab.Network.Backends.PicoTcp;

internal sealed unsafe partial class PicoTcpService(Action<bool> setNetworkState, Action<PicoTcpService, CancellationToken> runNetwork,
    IPAddress? localAddress = null, EthernetFrameOutput? sendEthernet = null)
{
    private readonly IPAddress? _localAddress = localAddress;
    private const int ModemOutputLimit = 1024;
    private const int EthernetInputLimit = 256;
    private const int TickMilliseconds = 5;
    private const int DnsPort = 53;
    private const string LegacyDns = "46.101.91.123";
    private const string CurrentDns = "dns.flyca.st";
    private const string OpenDns = "208.67.222.222";
    internal sealed record GamePortList(string[] GameIds, ushort[] UdpPorts, ushort[] TcpPorts);

    private static readonly GamePortList[] GamesPorts =
    [
        new(["MK-51171", "ALIEN FRONT"], [7980], []),
        new(["MK-51049", "HDR-0039", "MK-5104950"], [9789], []),
        new(["MK-51037", "HDR-0106" + "HDR-0073" + "GENERIC", "T44501M"], [12079, 20675], []),
        new(["HDR-0041"], [9879], []),
        new(["IND-161053"], [30099], []),
        new(["MK-51114"], [], [37001]),
        new(["MK-51138"], [5656], [5011, 10500, 10501, 10502, 10503]),
        new(["MK-51063", "HDR-0150", "MK-51178", "HDR-0197", "MK-5117850", "MK-51062", "HDR-0144",
             "MK-51168", "HDR-0196", "MK-51176"], [5502, 5503, 5656], [5011, 6666]),
        new(["T40214N", "T17717D 50"], [3512], [3512]),
        new(["MK-51140"], [6001], []),
        new(["T26702N"], [6500, 47624, 13139], [47624]),
        new(["MK-5114864", "MK-5112550"], [7648, 1285, 1028], []),
        new(["T40209N", "T17723D 05"], [6500, 47624], [47624]),
        new(["MK-51152", "HDR-0198"], [37171, 13713], []),
        new(["T22904N", "T7016D  50"], [], [17219]),
        new(["FASTER THAN SPEED"], [8888], []),
    ];

    private readonly ConcurrentQueue<byte> _toModem = new();
    private readonly ConcurrentQueue<byte> _toPico = new();
    private readonly object _ethernetGate = new();
    private readonly object _workerGate = new();
    private readonly ConcurrentQueue<ForwardRequest> _forwardRequests = new();
    private sealed record ForwardRequest(object Owner, IReadOnlyList<NatPortForward>? Rules, TaskCompletionSource Completion);

    internal void ChangeForwards(object owner, IReadOnlyList<NatPortForward>? rules)
    {
        lock (_workerGate)
        {
            if (_worker is not { IsCompleted: false } worker)
            {
                if (rules is null)
                    return;
                throw new InvalidOperationException("The NAT worker is stopped.");
            }

            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _forwardRequests.Enqueue(new ForwardRequest(owner, rules, completion));
            if (Task.WhenAny(completion.Task, worker).GetAwaiter().GetResult() == worker && !completion.Task.IsCompleted)
            {
                _forwardRequests.Clear();
                if (rules is null)
                    return;
                throw new InvalidOperationException("The NAT worker stopped while applying forwarding rules.");
            }
            completion.Task.GetAwaiter().GetResult();
        }
    }
    private Queue<byte[]> _ethernetInput = new();
    private Task? _worker;
    private CancellationTokenSource? _stop;
    private volatile bool _running;
    private volatile bool _passive = true;
    private volatile PicoDevice? _device;
    private volatile uint _publicIp;
    private volatile uint _afoIp;

    internal PicoIp4 PublicIp => new() { Address = _publicIp };
    internal PicoIp4 AfoIp => new() { Address = _afoIp };

    internal static PicoIp4 ResolveConfiguredDns(string configuredDns)
    {
        string dnsName = configuredDns == LegacyDns ? CurrentDns : configuredDns;
        try
        {
            IPAddress[] addresses = Dns.GetHostAddresses(dnsName, AddressFamily.InterNetwork);
            if (addresses.Length > 0)
            {
                Trace.TraceInformation($"{dnsName} IP is {addresses[0]}");
                return new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(addresses[0].GetAddressBytes()) };
            }
        }
        catch (SocketException error)
        {
            Trace.TraceWarning($"{dnsName}: {error.Message}");
        }

        Trace.TraceWarning($"Can't resolve {CurrentDns}. Using default {LegacyDns}");
        return new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(IPAddress.Parse(LegacyDns).GetAddressBytes()) };
    }

    internal Task ResolveDns(PicoIp4 dns, CancellationToken cancellation)
    {
        _publicIp = 0;
        _afoIp = 0;
        var publicResolver = new IPEndPoint(IPAddress.Parse(OpenDns), DnsPort);
        var afoResolver = new IPEndPoint(new IPAddress(dns.Address), DnsPort);
        Task publicQuery = PicoServiceDns.ResolveAsync(publicResolver, "myip.opendns.com",
            address => _publicIp = address.Address, cancellation, _localAddress);
        Task afoQuery = PicoServiceDns.ResolveAsync(afoResolver, "auriga.segasoft.com",
            address => _afoIp = address.Address, cancellation, _localAddress);
        return Task.WhenAll(publicQuery, afoQuery);
    }

    internal static GamePortList? FindGamePorts(string gameId)
    {
        foreach (GamePortList game in GamesPorts)
        {
            foreach (string id in game.GameIds)
            {
                if (gameId == id)
                    return game;
            }
        }
        return null;
    }

    private static PicoIp4 ParseIpv4(IPicoIpv4Protocol ipv4, ReadOnlySpan<byte> text)
    {
        PicoIp4 address = default;
        fixed (byte* value = text)
            ipv4.FromString(value, &address.Address);
        return address;
    }

    internal PicoDevice CreatePppDevice(IPicoPppOperations ppp, IPicoIpv4Protocol ipv4, PicoIp4 dns, out PicoIp4 peer)
    {
        PicoDevice device = ppp.Create() ?? throw new InvalidOperationException("PicoTCP ppp creation failed");
        bool configured = false;
        try
        {
            peer = ParseIpv4(ipv4, "192.168.167.2\0"u8);
            ppp.SetPeerIp(device, peer);
            PicoIp4 address = ParseIpv4(ipv4, "192.168.167.1\0"u8);
            ppp.SetIp(device, address);
            ppp.SetDns1(device, dns);
            ppp.SetSerialRead(device, ModemRead);
            ppp.SetSerialWrite(device, ModemWrite);
            ppp.SetSerialSpeed(device, static (_, _) => 0);
            device.Proxied = 1;
            ppp.Connect(device);
            configured = true;
            return device;
        }
        finally
        {
            if (!configured)
                ppp.Destroy(device);
        }
    }

    internal static PicoDevice CreateEthernetDevice(PicoStack stack, IPicoIpv4Protocol ipv4, PicoDhcpServer dhcp,
        PicoIp4 dns, out PicoIp4 peer, PicoDeviceSend? send = null, Ipv4Configuration? configuration = null,
        byte[]? gatewayMac = null)
    {
        var device = new PicoDevice();
        ReadOnlySpan<byte> macAddress = gatewayMac is null ? [0x0c, 0x0a, 0x0f, 0x0e, 0, 1] : gatewayMac;
        fixed (byte* mac = macAddress)
            if (stack.Devices.Initialize(device, "ETHPEER"u8, mac) != 0)
                throw new InvalidOperationException("PicoTCP eth creation failed");

        bool configured = false;
        try
        {
            device.Send = send;
            device.Proxied = 1;
            device.Input!.Protect();

            if (configuration is not null)
            {
                var gateway = new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(configuration.Gateway!.GetAddressBytes()) };
                var netmask = new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(configuration.Mask.GetAddressBytes()) };
                if (ipv4.AddLink(device, gateway, netmask) != 0)
                    throw new InvalidOperationException("PicoTCP gateway link creation failed");
                peer = default;
                configured = true;
                return device;
            }

            PicoIp4 address = ParseIpv4(ipv4, "192.168.169.1\0"u8);
            PicoIp4 mask = ParseIpv4(ipv4, "255.255.255.0\0"u8);
            ipv4.AddLink(device, address, mask);
            peer = ParseIpv4(ipv4, "192.168.169.2\0"u8);

            var settings = new PicoDhcpServerSetting
            {
                Device = (nuint)device.Identity,
                ServerIp = address,
                LeaseTime = unchecked((uint)IPAddress.HostToNetworkOrder(24 * 60 * 60)),
                Netmask = mask,
                PoolStart = peer.Address,
                PoolEnd = peer.Address,
                PoolNext = peer.Address,
                DnsServer = dns,
            };
            if (dhcp.Initiate(settings) != 0)
                Trace.TraceWarning("DHCP server init failed");
            configured = true;
            return device;
        }
        finally
        {
            if (!configured)
                stack.Devices.Destroy(device);
        }
    }

    internal long PicoTick(PicoStack stack, long expiry)
    {
        FeedEthernetFrames(stack);
        stack.Tick();
        return expiry + Stopwatch.Frequency * TickMilliseconds / 1000;
    }

    internal void RunNetwork(PicoStack stack, IPicoIpv4Protocol ipv4, IPicoPppOperations ppp, PicoDhcpServer dhcp,
        IPicoSocketOperations sockets, IPicoTcpProtocol tcp, string gameId, bool emulateBba, string configuredDns,
        IPortMappings? mappings, CancellationToken cancellation, Ipv4Configuration? configuration = null, byte[]? gatewayMac = null,
        IReadOnlyList<NatPortForward>? forwards = null, TaskCompletionSource? ready = null)
    {
        GamePortList? ports = FindGamePorts(gameId);
        if (ports is not null)
            Trace.TraceInformation($"Found network ports for game {gameId}");
        if (!emulateBba)
            PicoPpp.DontRejectVj = gameId is "6107117" or "610-7390" or "610-7391" ? 1 : 0;
        Task? portMappings = ports is not null && mappings is { IsInitialized: true }
            ? Task.Run(() =>
            {
                foreach (ushort port in ports.UdpPorts)
                    if (!mappings.AddPortMapping(port, tcp: false))
                        Trace.TraceWarning($"UPNP AddPortMapping UDP {port} failed");
                foreach (ushort port in ports.TcpPorts)
                    if (!mappings.AddPortMapping(port, tcp: true))
                        Trace.TraceWarning($"UPNP AddPortMapping TCP {port} failed");
            })
            : null;

        using var dnsStop = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        Task? dnsQueries = null;
        bool initialized = false;
        PicoDevice? device = null;
        PicoIp4 peer = default;
        UdpSink? udpSink = null;
        TcpSink? tcpSink = null;
        DirectPlay? directPlay = null;
        var acceptors = new List<TcpAcceptor>();
        var forwardingRules = new Stack<Action>();
        var forwardingBatches = new Dictionary<object, (IReadOnlyList<NatPortForward> Rules, Stack<Action> Releases)>();

        static void ReleaseBatch(Stack<Action> releases)
        {
            while (releases.TryPop(out var release))
                release();
        }

        void RegisterBatch(object owner, IReadOnlyList<NatPortForward> rules, UdpSink udp, DirectPlayDatagram processDatagram)
        {
            var releases = new Stack<Action>();
            try
            {
                foreach (var rule in rules)
                    releases.Push(RegisterForward(rule, udp, processDatagram));
                forwardingBatches.Add(owner, (rules, releases));
            }
            catch
            {
                ReleaseBatch(releases);
                throw;
            }
        }

        Action RegisterForward(NatPortForward rule, UdpSink udp, DirectPlayDatagram processDatagram)
        {
            var releases = new Stack<Action>();
            void Release()
            {
                while (releases.TryPop(out var release))
                    release();
            }

            bool registered = false;
            try
            {
                var guest = new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(rule.GuestAddress.GetAddressBytes()) };
                for (int offset = 0; offset <= rule.HostLast - rule.HostFirst; offset++)
                {
                    ushort hostPort = (ushort)(rule.HostFirst + offset);
                    ushort guestPort = (ushort)(rule.GuestFirst + offset);
                    if ((rule.Protocols & NatTransportProtocol.Udp) != 0)
                    {
                        udp.ForwardHostPort(guest, guestPort, hostPort);
                        releases.Push(() => udp.RemoveForward(guest, guestPort));
                    }
                    if ((rule.Protocols & NatTransportProtocol.Tcp) != 0)
                    {
                        var acceptor = new TcpAcceptor(hostPort,
                            socket => TcpSocket.Start(this, sockets, socket, guest, processDatagram, guestPort), _localAddress);
                        releases.Push(() =>
                        {
                            acceptors.Remove(acceptor);
                            CloseNetworkComponent(acceptor);
                        });
                        acceptor.Start();
                        acceptors.Add(acceptor);
                    }
                }
                registered = true;
                return Release;
            }
            finally
            {
                if (!registered)
                    Release();
            }
        }

        TcpAcceptor OpenAcceptor(ushort port)
        {
            var acceptor = new TcpAcceptor(port, socket =>
                TcpSocket.Start(this, sockets, socket, peer, directPlay!.ProcessOutPacket), _localAddress);
            acceptor.Start();
            return acceptor;
        }

        try
        {
            PicoIp4 dns = default;
            if (configuration is null)
            {
                dns = ResolveConfiguredDns(configuredDns);
                dnsQueries = ResolveDns(dns, dnsStop.Token);
            }
            if (stack.Initialize() != 0)
                throw new InvalidOperationException("PicoTCP stack initialization failed");
            initialized = true;

            device = emulateBba
                ? CreateEthernetDevice(stack, ipv4, dhcp, dns, out peer, SendEthernetFrame, configuration, gatewayMac)
                : CreatePppDevice(ppp, ipv4, dns, out peer);
            SetDevice(device);
            udpSink = new UdpSink(this, sockets, peer);
            directPlay = new DirectPlay(port => udpSink.FindSocket(port), OpenAcceptor, mappings);
            udpSink.SetDirectPlay(directPlay.ProcessOutPacket);
            tcpSink = new TcpSink(sockets, tcp, socket => TcpSocket.Connect(this, sockets, socket, directPlay.ProcessOutPacket));

            if (forwards is not null)
                foreach (var rule in forwards)
                    forwardingRules.Push(RegisterForward(rule, udpSink, directPlay.ProcessOutPacket));

            if (ports is not null)
            {
                foreach (ushort port in ports.UdpPorts)
                    udpSink.FindSocket(port);
                foreach (ushort port in ports.TcpPorts)
                {
                    TcpAcceptor? acceptor = null;
                    bool registered = false;
                    try
                    {
                        acceptor = OpenAcceptor(port);
                        acceptors.Add(acceptor);
                        registered = true;
                    }
                    catch (SocketException error)
                    {
                        Trace.TraceWarning($"Server TCP socket on port {port}: {error.Message}");
                    }
                    finally
                    {
                        if (!registered)
                            acceptor?.Dispose();
                    }
                }
            }

            long expiry = PicoTick(stack, Stopwatch.GetTimestamp());
            ready?.TrySetResult();
            while (!cancellation.IsCancellationRequested)
            {
                while (_forwardRequests.TryDequeue(out var request))
                {
                    try
                    {
                        bool hadPrevious = forwardingBatches.Remove(request.Owner, out var previous);
                        if (hadPrevious)
                            ReleaseBatch(previous.Releases);
                        if (request.Rules is { Count: > 0 } rules)
                        {
                            try
                            {
                                RegisterBatch(request.Owner, rules, udpSink, directPlay.ProcessOutPacket);
                            }
                            catch (Exception error) when (hadPrevious)
                            {
                                try
                                {
                                    RegisterBatch(request.Owner, previous.Rules, udpSink, directPlay.ProcessOutPacket);
                                }
                                catch (Exception rollback)
                                {
                                    throw new AggregateException("Failed to restore previous NAT rules.", error, rollback);
                                }
                                throw;
                            }
                        }
                        request.Completion.SetResult();
                    }
                    catch (Exception error)
                    {
                        request.Completion.SetException(error);
                    }
                }
                udpSink.Read();
                tcpSink.Poll();
                foreach (TcpAcceptor acceptor in acceptors)
                    acceptor.Poll();
                directPlay.Poll();
                long remaining = expiry - Stopwatch.GetTimestamp();
                if (remaining > 0)
                    cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds((double)remaining / Stopwatch.Frequency));
                if (!cancellation.IsCancellationRequested)
                    expiry = PicoTick(stack, expiry);
            }
        }
        finally
        {
            try
            {
                foreach (var batch in forwardingBatches.Values)
                    ReleaseBatch(batch.Releases);
                while (forwardingRules.TryPop(out var release))
                    release();
                foreach (TcpAcceptor acceptor in acceptors)
                    CloseNetworkComponent(acceptor);
                CloseNetworkComponent(tcpSink);
                CloseNetworkComponent(udpSink);
                CloseNetworkComponent(directPlay);

                if (initialized)
                    for (int index = 0; index < 3; index++)
                        stack.Tick();
            }
            finally
            {
                try
                {
                    if (device is not null)
                    {
                        if (emulateBba)
                        {
                            try { dhcp.Destroy((nuint)device.Identity); }
                            finally { stack.Devices.Destroy(device); }
                        }
                        else
                        {
                            ppp.Destroy(device);
                        }
                    }
                }
                finally
                {
                    SetDevice(null);
                    try
                    {
                        if (initialized)
                            stack.Deinitialize();
                    }
                    finally
                    {
                        try
                        {
                            dnsStop.Cancel();
                            try { dnsQueries?.GetAwaiter().GetResult(); }
                            catch (OperationCanceledException) when (dnsStop.IsCancellationRequested) { }
                        }
                        finally { portMappings?.GetAwaiter().GetResult(); }
                    }
                }
            }
        }
    }

    private static void CloseNetworkComponent(IDisposable? component)
    {
        try { component?.Dispose(); }
        catch (SocketException error)
        {
            Trace.TraceWarning($"Network shutdown failed: {error.Message}");
        }
    }

#if PICO_SUPPORT_ETH && PICO_SUPPORT_IPV4 && PICO_SUPPORT_TCP && !PICO_SUPPORT_IPV6 && !PICO_SUPPORT_DNS_CLIENT
    internal static PicoTcpService Create(Action<bool> setNetworkState, Func<string> gameId, Func<bool> emulateBba,
        IPAddress? localAddress, EthernetFrameOutput sendEthernet, Ipv4Configuration? configuration = null,
        byte[]? gatewayMac = null, IReadOnlyList<NatPortForward>? forwards = null, TaskCompletionSource? ready = null) =>
        new(setNetworkState, (service, cancellation) =>
        {
            StackLayers? layers = null;
            try
            {
                layers = new StackLayers();
                service.RunNetwork(layers.Stack, layers.Ip, layers.Ppp, layers.Dhcp, layers.Sockets, layers.Tcp,
                    gameId(), emulateBba(), CurrentDns, null, cancellation, configuration, gatewayMac, forwards, ready);
            }
            catch (Exception error) when (ready?.TrySetException(error) == true)
            {
            }
            finally
            {
                layers?.Dispose();
            }
        }, localAddress, sendEthernet);

    internal sealed class StackLayers : IPicoStackLayers, IPicoDhcpStack, IPicoPppNetwork, IDisposable
    {
        internal PicoStack Stack { get; }
        internal PicoIpv4 Ip { get; }
        internal PicoTcp Tcp { get; }
        internal PicoSocketOperations Sockets { get; }
        internal PicoPpp Ppp { get; }
        internal PicoDhcpServer Dhcp { get; }
        private readonly PicoFragments _fragments;
        private readonly PicoArp _arp;
        private readonly PicoIcmp4 _icmp;
        private PicoError _error;

        internal StackLayers()
        {
            Stack = new PicoStack(this);
            Ip = new PicoIpv4(SetError);
            _fragments = new PicoFragments(Stack, SetError);
            _arp = new PicoArp(Stack, Ip, () => unchecked((uint)(TimeMilliseconds() / 1000)), DestroyTree, SetError);
            _icmp = new PicoIcmp4(Ip, SetError
#if PICO_SUPPORT_PING
                , Stack, DestroyTree
#endif
                );
            Tcp = new PicoTcp(Stack, SetError);
#if PICO_SUPPORT_MCAST
            var multicast = new PicoSocketMulticast(Ip, SetError);
#endif
            Sockets = new PicoSocketOperations(SetError, Ip, new PicoSocketUdpOperations(SetError, this
#if PICO_SUPPORT_MCAST
                , multicast
#endif
                ), new PicoSocketTcp(Tcp, SetError), Stack, Tcp
#if PICO_SUPPORT_MCAST
                , multicast.DeleteMemberships
#endif
                );
            Ppp = new PicoPpp(Stack, this);
            Dhcp = new PicoDhcpServer(this);
            Tcp.BindSockets(Sockets);
            Tcp.BindIpv4(Ip);
            Ipv4 = Ip.BindProtocol(Stack, _fragments, Sockets);
        }

        public PicoProtocol Ipv4 { get; }
        public int Error
        {
            get => (int)_error;
            set => _error = (PicoError)value;
        }

        public void SetError(PicoError error) => _error = error;
        public ulong TimeMilliseconds() => unchecked((ulong)Environment.TickCount64);
        public void Idle() => Thread.Sleep(TickMilliseconds);
        public void ReceiveDatalink(PicoFrame* frame) => Stack.ReceiveDatalink(frame);
        public void CleanupIpv4Links(PicoDevice device) => Ip.CleanupLinks(device);
        public bool IsIpv4Broadcast(uint address) => Ip.IsBroadcast(address) != 0;
        public bool IsIpv4Multicast(uint address) => PicoIpv4.IsMulticast(address) != 0;
        public bool FindIpv4Link(PicoIp4 address) => Ip.GetLink(&address) != null;
        public int ArpReceive(PicoFrame* frame) => _arp.Receive(frame);
        public PicoEth* ArpGet(PicoFrame* frame) => _arp.Get(frame);
        public void ArpPostpone(PicoFrame* frame) => _arp.Postpone(frame);
        public void InitializeArp() => _arp.Initialize();
        public void DeinitializeArp() => _arp.Deinitialize();
        public uint DeviceOverhead(void* device) => PicoDevice.FromIdentity(device).Overhead;
        public PicoEth* DeviceMac(void* device) => &PicoDevice.FromIdentity(device).Ethernet->Mac;
        public int DeviceBroadcast(PicoFrame* frame) => Stack.Devices.Broadcast(frame);
        public int SendToDevice(PicoFrame* frame) => Stack.SendToDevice(frame);
        public int SendNetwork(PicoFrame* frame) => Stack.SendNetwork(frame);
        public void StoreNetworkOrigin(void* destination, PicoFrame* frame) => PicoStack.StoreNetworkOrigin(destination, frame);
        public PicoSocket ResolveSocket(void* socket) => PicoSocketOperations.ResolveSocket(socket);
        public int ProcessTransportInput(PicoProtocol protocol, PicoFrame* frame) => Sockets.ProcessTransportInput(protocol, frame);
        public int LoopSockets(int score) => Sockets.Loop(score);

        public PicoProtocol? GetTransport(byte number) => number switch
        {
            ProtocolTcp => Tcp.Protocol,
            ProtocolUdp => Stack.Udp.Protocol,
#if PICO_SUPPORT_ICMP4
            ProtocolIcmp4 => _icmp.BindProtocol(),
#endif
            _ => null,
        };

        public void Icmp4ParameterProblem(PicoFrame* frame, ushort offset) => _icmp.ParameterProblem(frame, unchecked((byte)offset));
#if PICO_SUPPORT_ICMP4
        public void Icmp4PortUnreachable(PicoFrame* frame) => _icmp.PortUnreachable(frame);
        public void Icmp4ProtocolUnreachable(PicoFrame* frame) => _icmp.ProtocolUnreachable(frame);
        public void Icmp4DestinationUnreachable(PicoFrame* frame) => _icmp.DestinationUnreachable(frame);
        public void Icmp4TtlExpired(PicoFrame* frame) => _icmp.TtlExpired(frame);
        public void Icmp4FragmentExpired(PicoFrame* frame) => _icmp.FragmentExpired(frame);
        public void Icmp4PacketTooBig(PicoFrame* frame) => _icmp.MtuExceeded(frame);
#endif

        public int DestroyTree(PicoTree tree, PicoTreeDeleteKey delete)
        {
            foreach (PicoTreeNode node in tree.TraverseSafe())
            {
                object? key = node.Key;
                tree.Delete(key);
                int result = delete(ref key);
                if (result != 0)
                    return result;
            }
            return 0;
        }

        public int TreeDestroy(PicoTree tree, PicoTreeDeleteKey delete) => DestroyTree(tree, delete);

        public PicoDhcpIpv4Link? Ipv4LinkGet(PicoIp4 address)
        {
            PicoIpv4Link* link = Ip.GetLink(&address);
            return link == null ? null : new PicoDhcpIpv4Link((nuint)link->Device, link->Address, link->Netmask);
        }

        public nuint Ipv4LinkFind(PicoIp4 address)
        {
            PicoDevice? device = Ip.FindLinkDevice(&address);
            return device is null ? 0 : (nuint)device.Identity;
        }

        public PicoIp4? ArpReverseLookup(ReadOnlySpan<byte> hardwareAddress)
        {
            fixed (byte* bytes = hardwareAddress)
            {
                PicoIp4* address = _arp.ReverseLookup((PicoEth*)bytes);
                return address == null ? null : *address;
            }
        }

        public void ArpCreateEntry(ReadOnlySpan<byte> hardwareAddress, PicoIp4 address, nuint device)
        {
            fixed (byte* bytes = hardwareAddress)
                _arp.CreateEntry(bytes, address, PicoDevice.FromIdentity((void*)device));
        }

        public nuint SocketOpen(byte network, byte transport, Action<ushort, nuint> wakeup)
        {
            PicoSocket? socket = Sockets.Open(network, transport,
                (events, source) => wakeup(events, (nuint)PicoSocketOperations.GetSocketIdentity(source)));
            return socket is null ? 0 : (nuint)PicoSocketOperations.GetSocketIdentity(socket);
        }

        public int SocketBind(nuint socket, PicoIp4 address, ref ushort port)
        {
            fixed (ushort* localPort = &port)
                return Sockets.Bind(ResolveSocket((void*)socket), &address, localPort);
        }

        public int SocketReceiveFrom(nuint socket, Span<byte> buffer)
        {
            fixed (byte* bytes = buffer)
                return Sockets.ReceiveFrom(ResolveSocket((void*)socket), bytes, buffer.Length, null, null);
        }

        public int SocketSendTo(nuint socket, ReadOnlySpan<byte> buffer, PicoIp4 destination, ushort port)
        {
            fixed (byte* bytes = buffer)
                return Sockets.SendTo(ResolveSocket((void*)socket), bytes, buffer.Length, &destination, port);
        }

        public PicoIp4 SocketLocalAddress(nuint socket) => ResolveSocket((void*)socket).LocalAddress.Ipv4;
        public void SocketClose(nuint socket) => Sockets.Close(ResolveSocket((void*)socket));
        public void SocketDeleteImmediate(nuint socket) => Sockets.DeleteImmediate(ResolveSocket((void*)socket));

        public void AddIpv4Link(PicoPppDevice device, PicoIp4 ip, PicoIp4 netmask) => Ip.AddLink(device, ip, netmask);
        public object? GetIpv4Link(PicoPppDevice device)
        {
            PicoIpv4Link* link = Ip.GetLinkByDevice(device);
            return link == null ? null : (nint)link;
        }

        public void AddIpv4Route(PicoIp4 destination, PicoIp4 netmask, PicoIp4 gateway, int metric, object? link) =>
            Ip.AddRoute(destination, netmask, gateway, metric, link is nint address ? (PicoIpv4Link*)address : null);

        public void DeinitializeDhcpServer() => Dhcp.Deinitialize();
        public void DeinitializePpp() => Ppp.Deinitialize();
        public void DeinitializeIcmp4() => _icmp.Deinitialize();
        public void DeinitializeFragments() => _fragments.Deinitialize();
        public void DeinitializeSockets() => Sockets.Deinitialize();
        public void DeinitializeTcp() => ((IPicoTcpProtocol)Tcp).Deinitialize();
        public void Dispose() => Ip.UnbindProtocol();
    }
#endif

    public partial bool Start()
    {
        setNetworkState(true);
        lock (_workerGate)
        {
            if (_running)
                return false;

            _running = true;
            var stop = new CancellationTokenSource();
            _stop = stop;
            try
            {
                _worker = Task.Factory.StartNew(() => Run(stop.Token), CancellationToken.None,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
            catch
            {
                _running = false;
                _stop = null;
                stop.Dispose();
                setNetworkState(false);
                throw;
            }
            return true;
        }
    }

    private void Run(CancellationToken cancellation)
    {
        _passive = true;
        _toModem.Clear();
        _toPico.Clear();
        try
        {
            runNetwork(this, cancellation);
        }
        finally
        {
            _device = null;
        }
    }

    public partial void Stop()
    {
        setNetworkState(false);
        lock (_workerGate)
        {
            _running = false;
            try
            {
                if (_stop is { } stop)
                {
                    try { stop.Cancel(); }
                    finally { _worker?.GetAwaiter().GetResult(); }
                }
            }
            finally
            {
                _worker = null;
                _stop?.Dispose();
                _stop = null;
                lock (_ethernetGate)
                    _ethernetInput.Clear();
            }
        }
    }

    public void Dispose() => Stop();

    internal int ModemRead(PicoDevice device, void* buffer, int length)
    {
        byte* destination = (byte*)buffer;
        int count = 0;
        while (count < length && _toPico.TryDequeue(out byte value))
        {
            *destination++ = value;
            count++;
        }
        return count;
    }

    internal int ModemWrite(PicoDevice device, void* buffer, int length)
    {
        byte* source = (byte*)buffer;
        for (int index = 0; index < length; index++)
        {
            while (_toModem.Count > ModemOutputLimit)
            {
                if (!_running)
                    return 0;
                Thread.Sleep(TickMilliseconds);
            }
            _toModem.Enqueue(*source++);
        }
        return length;
    }

    public partial void WriteModem(byte value)
    {
        if (_passive)
        {
            _toModem.Clear();
            _passive = false;
        }
        _toPico.Enqueue(value);
    }

    public partial int ReadModem() =>
        !_passive && _toModem.TryDequeue(out byte value) ? value : -1;

    public partial int ModemAvailable() => _passive ? 0 : _toModem.Count;

    internal void SetDevice(PicoDevice? device) => _device = device;

    public partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        if (_device is null)
            Start();
        lock (_ethernetGate)
        {
            if (_ethernetInput.Count < EthernetInputLimit)
                _ethernetInput.Enqueue(frame.ToArray());
        }
    }

    internal void FeedEthernetFrames(PicoStack stack)
    {
        Queue<byte[]> frames;
        lock (_ethernetGate)
        {
            frames = _ethernetInput;
            _ethernetInput = new Queue<byte[]>();
        }

        if (_device is not { } device)
            return;
        foreach (byte[] frame in frames)
        {
            fixed (byte* data = frame)
                stack.Receive(device, data, (uint)frame.Length);
        }
    }

    private int SendEthernetFrame(PicoDevice device, void* buffer, int length) =>
        sendEthernet?.Invoke(new ReadOnlySpan<byte>(buffer, length)) ?? 0;

    internal delegate void HostDatagram(ReadOnlySpan<byte> data, uint sourceAddress, ushort sourcePort);
    internal delegate void DirectPlayDatagram(ReadOnlySpan<byte> data);

    internal interface ITcpConnection : IDisposable
    {
        void Poll();
    }

    internal sealed class TcpSocket : ITcpConnection
    {
        private const uint AlienFrontOriginal = 0x83f2fb3f;
        private const uint InternetGamePackOriginal = 0xef2bd2cc;
        private enum State { Connecting, Established, Closed }

        private readonly IPicoSocketOperations _operations;
        private readonly PicoTcpService _service;
        private readonly Socket _host;
        private readonly byte[] _input = new byte[536];
        private readonly byte[] _output = new byte[1510];
        private DirectPlayDatagram? _directPlay;
        private PicoSocket? _pico;
        private State _hostState;
        private State _picoState;
        private Task? _connecting;
        private bool _hostOpen = true;
        private bool _closing;
        private bool _hostReadInProgress;
        private bool _picoReadInProgress;
        private ushort _pendingEvent;
        private int _picoPendingWrite;
        private int _hostPendingWrite;
        private int _hostWritten;
        private string _name = string.Empty;

        private TcpSocket(PicoTcpService service, IPicoSocketOperations operations, Socket host, DirectPlayDatagram directPlay)
        {
            _service = service;
            _operations = operations;
            _host = host;
            _directPlay = directPlay;
        }

        internal static TcpSocket Connect(PicoTcpService service, IPicoSocketOperations operations, PicoSocket pico,
            DirectPlayDatagram directPlay)
        {
            var host = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            TcpSocket? connection = null;
            bool started = false;
            try
            {
                connection = new TcpSocket(service, operations, host, directPlay);
                connection.AttachPicoSocket(pico);
                uint address = pico.LocalAddress.Ipv4.Address;
                if (address is AlienFrontOriginal or InternetGamePackOriginal)
                    address = service.AfoIp.Address;
                connection._picoState = State.Established;
                var endpoint = new IPEndPoint(new IPAddress(address), WirePort(pico.LocalPort));
                connection.SetName(endpoint);
                if (service._localAddress is { } localAddress)
                    host.Bind(new IPEndPoint(localAddress, 0));
                connection._connecting = host.ConnectAsync(endpoint);
                started = true;
                return connection;
            }
            finally
            {
                if (!started)
                {
                    if (connection is not null)
                        connection.Dispose();
                    else
                        host.Dispose();
                }
            }
        }

        internal static TcpSocket Start(PicoTcpService service, IPicoSocketOperations operations, Socket host,
            PicoIp4 peer, DirectPlayDatagram directPlay, ushort guestPort = 0)
        {
            var connection = new TcpSocket(service, operations, host, directPlay);
            bool started = false;
            try
            {
                PicoSocket? pico = operations.Open(ProtocolIpv4, ProtocolTcp, null);
                if (pico is null)
                {
                    Trace.TraceInformation("pico_socket_open failed");
                    started = true;
                    return connection;
                }

                connection.AttachPicoSocket(pico);
                var endpoint = (IPEndPoint)host.RemoteEndPoint!;
                connection.SetName(endpoint);
                pico.LocalAddress.Ipv4.Address = BinaryPrimitives.ReadUInt32LittleEndian(endpoint.Address.GetAddressBytes());
                pico.LocalPort = WirePort((ushort)endpoint.Port);
                ushort localPort = guestPort != 0 ? guestPort : (ushort)((IPEndPoint)host.LocalEndPoint!).Port;
                if (operations.Connect(pico, &peer, WirePort(localPort)) != 0)
                {
                    Trace.TraceInformation("pico_socket_connect failed");
                    operations.Close(pico);
                    started = true;
                    return connection;
                }

                connection._hostState = State.Established;
                host.NoDelay = true;
                host.Blocking = false;
                started = true;
                return connection;
            }
            finally
            {
                if (!started)
                    connection.Dispose();
            }
        }

        private void SetName(IPEndPoint endpoint)
        {
            string port = _host.LocalEndPoint is IPEndPoint local ? local.Port.ToString() : "?";
            _name = $"{port} -> {endpoint}";
        }

        private void AttachPicoSocket(PicoSocket socket)
        {
            _pico = socket;
            socket.Wakeup = (events, _) => PicoCallback(events);
        }

        private void DetachPicoSocket()
        {
            _picoState = State.Closed;
            if (_pico is { } socket)
            {
                socket.Wakeup = null;
                _pico = null;
            }
        }

        private void CloseHost()
        {
            if (!_hostOpen)
                return;
            _hostOpen = false;
            _host.Dispose();
        }

        private void CloseAll()
        {
            _hostState = State.Closed;
            try { CloseHost(); }
            finally
            {
                _picoState = State.Closed;
                if (!_closing && _pico is { } socket)
                {
                    _closing = true;
                    try { _operations.Close(socket); }
                    finally { _closing = false; }
                }
            }
        }

        private void OnConnect(Task connection)
        {
            try
            {
                connection.GetAwaiter().GetResult();
            }
            catch (SocketException error)
            {
                Trace.TraceInformation($"TcpSocket[{_name}] outbound_connect failed: {error.Message}");
                CloseAll();
                return;
            }

            _hostState = State.Established;
            _host.NoDelay = true;
            _host.Blocking = false;
            SetName((IPEndPoint)_host.RemoteEndPoint!);
            Trace.WriteLine($"TcpSocket[{_name}] outbound connected");
            ReadAsync();
            PicoCallback(0);
        }

        private void ReadAsync()
        {
            if (_hostReadInProgress || _hostState != State.Established)
                return;
            Debug.Assert(_picoPendingWrite == 0);
            _hostReadInProgress = true;
        }

        private void OnRead(SocketException? error, int length)
        {
            _hostReadInProgress = false;
            if (error is not null || length == 0)
            {
                if (error is not null && error.SocketErrorCode != SocketError.OperationAborted)
                    Trace.TraceInformation($"TcpSocket[{_name}] read error {error.Message}");
                else
                    Trace.WriteLine($"TcpSocket[{_name}] host EOF");
                if (_pico is { } socket)
                {
                    if (_picoState == State.Established)
                        _operations.Shutdown(socket, ShutdownWrite);
                    else if (_picoState == State.Closed)
                        _operations.Close(socket);
                }
                _hostState = State.Closed;
                return;
            }

            if (_pico is not { } pico)
                return;
            Trace.WriteLine($"TcpSocket[{_name}] inbound {length} bytes");
            if (pico.RemotePort == WirePort(5011) && length >= 5 && _input[0] == 1)
                BinaryPrimitives.WriteUInt32LittleEndian(_input.AsSpan(1), pico.LocalAddress.Ipv4.Address);
            _picoPendingWrite = length;
            PicoCallback(EventWrite);
        }

        private void PollRead()
        {
            if (!_hostReadInProgress || !_host.Poll(0, SelectMode.SelectRead))
                return;
            int length;
            try { length = _host.Receive(_input.AsSpan(), SocketFlags.None); }
            catch (SocketException error)
            {
                if (error.SocketErrorCode != SocketError.WouldBlock)
                    OnRead(error, 0);
                return;
            }
            OnRead(null, length);
        }

        private void OnWritten(SocketException? error, int length)
        {
            _hostPendingWrite = 0;
            _hostWritten = 0;
            if (error is not null)
            {
                Trace.TraceInformation($"TcpSocket[{_name}] write error: {error.Message}");
                CloseAll();
            }
            else
            {
                Trace.WriteLine($"TcpSocket[{_name}] outbound {length} bytes");
                PicoCallback(_pico is not null && _picoState != State.Closed ? EventRead : (ushort)0);
            }
        }

        private void PollWrite()
        {
            if (_hostPendingWrite == 0 || !_host.Poll(0, SelectMode.SelectWrite))
                return;
            try
            {
                _hostWritten += _host.Send(_output.AsSpan(_hostWritten, _hostPendingWrite - _hostWritten), SocketFlags.None);
            }
            catch (SocketException error)
            {
                if (error.SocketErrorCode != SocketError.WouldBlock)
                    OnWritten(error, 0);
                return;
            }
            if (_hostWritten == _hostPendingWrite)
                OnWritten(null, _hostWritten);
        }

        private void PicoCallback(ushort events)
        {
            events |= _pendingEvent;
            _pendingEvent = 0;
            if (_pico is not { } pico)
                return;
            if (!_hostOpen)
            {
                if ((events & EventDelete) != 0)
                    DetachPicoSocket();
                else if (!_closing)
                {
                    if (events != EventFin)
                        Trace.TraceInformation($"TcpSocket[{_name}] host socket is closed (ev {events:x}, pendingW {_picoPendingWrite})");
                    CloseAll();
                }
                return;
            }

            if ((events & EventRead) != 0)
            {
                Debug.Assert(_picoState != State.Closed);
                if (_hostState == State.Connecting || _hostPendingWrite != 0)
                {
                    _pendingEvent |= EventRead;
                }
                else
                {
                    _picoReadInProgress = true;
                    int length;
                    try
                    {
                        fixed (byte* bytes = _output)
                            length = _operations.Read(pico, bytes, _output.Length);
                    }
                    finally { _picoReadInProgress = false; }
                    Trace.WriteLine($"TcpSocket[{_name}] read event: pico.state {_picoState}, {length} bytes");
                    if (length > 0)
                    {
                        if (pico.LocalPort == WirePort(5011) && length >= 5 && _output[0] == 1)
                            BinaryPrimitives.WriteUInt32LittleEndian(_output.AsSpan(1), _service.PublicIp.Address);
                        else
                            _directPlay?.Invoke(_output.AsSpan(0, length));
                        _hostPendingWrite = length;
                    }
                    else if (length < 0)
                    {
                        Trace.TraceInformation($"TcpSocket[{_name}] pico read error");
                        if (_hostOpen)
                        {
                            if (_hostState == State.Closed)
                                CloseHost();
                            else
                                _host.Shutdown(SocketShutdown.Send);
                        }
                        _operations.Close(pico);
                        _picoState = State.Closed;
                    }
                }
            }

            if ((events & EventWrite) != 0)
            {
                if (_picoPendingWrite > 0)
                {
                    Trace.WriteLine($"TcpSocket[{_name}] write event: pico.state {_picoState}, {_picoPendingWrite} bytes");
                    if (_picoState == State.Connecting)
                    {
                        _pendingEvent |= EventWrite;
                    }
                    else
                    {
                        int sent;
                        fixed (byte* bytes = _input)
                            sent = _operations.Write(pico, bytes, _picoPendingWrite);
                        if (sent < 0)
                        {
                            Trace.TraceInformation($"TcpSocket[{_name}] pico send error");
                            _picoPendingWrite = 0;
                            CloseAll();
                        }
                        else if (sent < _picoPendingWrite)
                        {
                            if (sent > 0)
                            {
                                Trace.TraceWarning($"TcpSocket[{_name}] Partial pico send: {_picoPendingWrite} -> {sent}");
                                _hostState = State.Closed;
                            }
                        }
                        else
                        {
                            _picoPendingWrite = 0;
                            ReadAsync();
                        }
                    }
                }
                else
                {
                    ReadAsync();
                }
            }

            if ((events & EventConnection) != 0)
            {
                Trace.WriteLine($"TcpSocket[{_name}] connect event");
                Debug.Assert(_picoState == State.Connecting);
                _picoState = State.Established;
                ReadAsync();
            }
            if ((events & EventClose) != 0)
            {
                if (_pendingEvent == 0 && !_picoReadInProgress && _hostPendingWrite == 0)
                {
                    _picoState = State.Closed;
                    if (_hostOpen)
                    {
                        _operations.Shutdown(pico, ShutdownRead);
                        _host.Shutdown(SocketShutdown.Send);
                    }
                    else
                    {
                        _operations.Close(pico);
                    }
                }
                else
                {
                    _pendingEvent |= EventClose;
                }
            }
            if ((events & EventFin) != 0)
            {
                if (_pendingEvent == 0 && _hostPendingWrite == 0 && !_picoReadInProgress)
                    CloseAll();
                else
                    _pendingEvent |= EventFin;
            }
            if ((events & EventError) != 0)
            {
                Trace.TraceInformation($"TcpSocket[{_name}] Pico socket error received");
                CloseAll();
            }
            if ((events & EventDelete) != 0)
                DetachPicoSocket();
        }

        public void Poll()
        {
            if (_connecting is { IsCompleted: true } connection)
            {
                _connecting = null;
                OnConnect(connection);
            }
            if (_hostOpen)
                PollRead();
            if (_hostOpen)
                PollWrite();
        }

        public void Dispose()
        {
            try { CloseAll(); }
            finally
            {
                try
                {
                    if (_connecting is { } connection)
                    {
                        try { connection.GetAwaiter().GetResult(); }
                        catch (Exception error) when (error is SocketException or ObjectDisposedException) { }
                    }
                }
                finally
                {
                    _connecting = null;
                    DetachPicoSocket();
                    _directPlay = null;
                }
            }
        }
    }

    internal sealed class TcpAcceptor : IDisposable
    {
        private readonly Socket _acceptor;
        private readonly Func<Socket, ITcpConnection> _startConnection;
        private readonly List<ITcpConnection> _sockets = [];
        private bool _accepting;

        internal TcpAcceptor(ushort port, Func<Socket, ITcpConnection> startConnection, IPAddress? localAddress = null)
        {
            _startConnection = startConnection;
            _acceptor = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            bool opened = false;
            try
            {
                _acceptor.Bind(new IPEndPoint(localAddress ?? IPAddress.Any, port));
                _acceptor.Listen();
                _acceptor.Blocking = false;
                opened = true;
            }
            finally
            {
                if (!opened)
                    _acceptor.Dispose();
            }
        }

        internal ushort LocalPort => (ushort)((IPEndPoint)_acceptor.LocalEndPoint!).Port;

        internal void Start() => _accepting = true;

        internal void Poll()
        {
            if (_accepting && _acceptor.Poll(0, SelectMode.SelectRead))
                OnAccept();
            for (int index = 0; index < _sockets.Count; index++)
                _sockets[index].Poll();
        }

        private void OnAccept()
        {
            Socket accepted;
            try
            {
                accepted = _acceptor.Accept();
            }
            catch (SocketException error)
            {
                if (error.SocketErrorCode != SocketError.OperationAborted)
                    Trace.TraceInformation($"accept failed: {error.Message}");
                _accepting = false;
                return;
            }

            ITcpConnection? connection = null;
            bool registered = false;
            try
            {
                Trace.WriteLine($"Inbound TCP connection to port {LocalPort} from {accepted.RemoteEndPoint}");
                connection = _startConnection(accepted);
                _sockets.Add(connection);
                registered = true;
            }
            finally
            {
                if (!registered)
                {
                    if (connection is not null)
                        connection.Dispose();
                    else
                        accepted.Dispose();
                }
            }
        }

        public void Dispose()
        {
            _accepting = false;
            try { _acceptor.Dispose(); }
            finally
            {
                try
                {
                    foreach (ITcpConnection socket in _sockets)
                        socket.Dispose();
                }
                finally
                {
                    _sockets.Clear();
                }
            }
        }
    }

    internal sealed class TcpSink : IDisposable
    {
        private readonly IPicoSocketOperations _operations;
        private readonly IPicoTcpProtocol _protocol;
        private readonly Func<PicoSocket, ITcpConnection> _connect;
        private readonly List<ITcpConnection> _sockets = [];
        private PicoSocket? _socket;

        internal TcpSink(IPicoSocketOperations operations, IPicoTcpProtocol protocol, Func<PicoSocket, ITcpConnection> connect)
        {
            _operations = operations;
            _protocol = protocol;
            _connect = connect;
            _socket = operations.Open(ProtocolIpv4, ProtocolTcp, PicoCallback);
            if (_socket is null)
            {
                Trace.TraceError("error opening TCP socket");
                return;
            }

            bool initialized = false;
            try
            {
                int yes = 1;
                operations.SetOption(_socket, TcpNoDelay, &yes);
                PicoIp4 address = default;
                ushort port = 0;
                if (operations.Bind(_socket, &address, &port) < 0)
                    Trace.TraceError($"error binding TCP socket to port {WirePort(port)}");
                else if (operations.Listen(_socket, 10) != 0)
                    Trace.TraceError($"error listening on port {WirePort(port)}");
                initialized = true;
            }
            finally
            {
                if (!initialized)
                    Dispose();
            }
        }

        private void PicoCallback(ushort events, PicoSocket source)
        {
            if (_socket is not { } listener)
            {
                Trace.TraceWarning("Pico callback with null tcp socket");
                return;
            }

            if ((events & EventConnection) != 0)
            {
                PicoIp4 origin = default;
                ushort port = 0;
                PicoSocket? accepted = _operations.Accept(listener, &origin, &port);
                if (accepted is null)
                {
                    Trace.TraceInformation("pico_socket_accept error");
                }
                else
                {
                    ITcpConnection? connection = null;
                    bool registered = false;
                    try
                    {
                        Trace.WriteLine($"TcpSink: Outbound from port {WirePort(port)} to {new IPAddress(accepted.LocalAddress.Ipv4.Address)}:{WirePort(accepted.LocalPort)}");
                        int yes = 1;
                        _operations.SetOption(accepted, TcpNoDelay, &yes);
                        _protocol.SetLinger(accepted, 10000);
                        connection = _connect(accepted);
                        _sockets.Add(connection);
                        registered = true;
                    }
                    finally
                    {
                        if (!registered)
                        {
                            if (connection is not null)
                                connection.Dispose();
                            else
                                _operations.Close(accepted);
                        }
                    }
                }
            }

            if ((events & EventError) != 0)
            {
                Trace.TraceInformation("TcpSink error");
                _operations.Close(listener);
            }
            if ((events & EventFin) != 0)
                _operations.Close(listener);
            if ((events & (EventRead | EventWrite)) != 0)
                Trace.TraceWarning($"TcpSink: R/W event {events:x}");
            if ((events & EventDelete) != 0)
            {
                listener.Wakeup = null;
                _socket = null;
            }
        }

        internal void Poll()
        {
            foreach (ITcpConnection socket in _sockets)
                socket.Poll();
        }

        public void Dispose()
        {
            try
            {
                if (_socket is { } socket)
                {
                    try { _operations.Close(socket); }
                    finally
                    {
                        socket.Wakeup = null;
                        _socket = null;
                    }
                }
            }
            finally
            {
                try
                {
                    foreach (ITcpConnection socket in _sockets)
                        socket.Dispose();
                }
                finally
                {
                    _sockets.Clear();
                }
            }
        }
    }

    internal sealed class UdpSocket : IDisposable
    {
        private readonly Socket _socket;
        private readonly HostDatagram _receive;
        private readonly byte[] _receiveBuffer = new byte[1510];
        private bool _reading;

        internal UdpSocket(ushort port, HostDatagram receive, IPAddress? localAddress = null)
        {
            _receive = receive;
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            bool opened = false;
            try
            {
                _socket.Bind(new IPEndPoint(localAddress ?? IPAddress.Any, port));
                _socket.EnableBroadcast = true;
                _socket.Blocking = false;
                opened = true;
            }
            finally
            {
                if (!opened)
                    _socket.Dispose();
            }
        }

        internal ushort LocalPort => (ushort)((IPEndPoint)_socket.LocalEndPoint!).Port;

        internal void Start() => _reading = true;

        internal void SendTo(ReadOnlySpan<byte> data, uint address, ushort port)
        {
            var destination = new IPEndPoint(new IPAddress(address), port);
            Trace.WriteLine($"UdpSocket: outbound {data.Length} bytes from {LocalPort} to {destination}");
            try
            {
                _socket.SendTo(data, SocketFlags.None, destination);
            }
            catch (SocketException error) when (error.SocketErrorCode == SocketError.WouldBlock)
            {
            }
            catch (SocketException error)
            {
                Trace.TraceInformation($"UDP sendto failed: {error.Message}");
            }
        }

        internal void Read()
        {
            if (!_reading || !_socket.Poll(0, SelectMode.SelectRead))
                return;

            EndPoint peer = new IPEndPoint(IPAddress.Any, 0);
            int length;
            try
            {
                length = _socket.ReceiveFrom(_receiveBuffer.AsSpan(), SocketFlags.None, ref peer);
            }
            catch (SocketException error)
            {
                Trace.TraceInformation($"UDP recv_from failed: {error.Message}");
                _reading = false;
                return;
            }

            var source = (IPEndPoint)peer;
            Trace.WriteLine($"UdpSocket: received {length} bytes from {source}");
            if (length == 0)
                Trace.TraceWarning("Received empty datagram");

            uint sourceAddress = BinaryPrimitives.ReadUInt32LittleEndian(source.Address.GetAddressBytes());
            if (LocalPort != source.Port || !PicoHostDns.IsLocalAddress(sourceAddress))
                _receive(_receiveBuffer.AsSpan(0, length), sourceAddress, (ushort)source.Port);
        }

        public void Dispose()
        {
            try { _socket.Dispose(); }
            finally { _reading = false; }
        }
    }

    internal sealed class UdpSink : IDisposable
    {
        private readonly PicoTcpService _service;
        private readonly IPicoSocketOperations _operations;
        private readonly PicoIp4 _peer;
        private readonly Dictionary<(uint Address, ushort Port), UdpSocket> _sockets = [];
        private PicoSocket? _socket;
        private DirectPlayDatagram? _directPlay;

        internal UdpSink(PicoTcpService service, IPicoSocketOperations operations, PicoIp4 peer)
        {
            _service = service;
            _operations = operations;
            _peer = peer;
            _socket = operations.Open(ProtocolIpv4, ProtocolUdp, PicoCallback);
            if (_socket is null)
            {
                Trace.TraceError("error opening UDP socket");
                return;
            }

            PicoIp4 address = default;
            ushort port = 0;
            bool initialized = false;
            try
            {
                if (operations.Bind(_socket, &address, &port) < 0)
                    Trace.TraceError($"error binding UDP socket to port {WirePort(port)}");
                initialized = true;
            }
            finally
            {
                if (!initialized)
                    Dispose();
            }
        }

        internal void SetDirectPlay(DirectPlayDatagram directPlay) => _directPlay = directPlay;

        internal UdpSocket? FindSocket(ushort port) => FindSocket(_peer, port);

        internal void ForwardHostPort(PicoIp4 guest, ushort guestPort, ushort hostPort)
        {
            var key = (guest.Address, guestPort);
            var socket = new UdpSocket(hostPort,
                (data, address, sourcePort) => ReceiveFromHost(guest, guestPort, data, address, sourcePort), _service._localAddress);
            bool registered = false;
            try
            {
                socket.Start();
                _sockets.Add(key, socket);
                registered = true;
            }
            finally
            {
                if (!registered)
                    socket.Dispose();
            }
        }

        internal void RemoveForward(PicoIp4 guest, ushort guestPort)
        {
            if (_sockets.Remove((guest.Address, guestPort), out var socket))
                CloseNetworkComponent(socket);
        }

        private UdpSocket? FindSocket(PicoIp4 guest, ushort port)
        {
            var key = (guest.Address, port);
            if (_sockets.TryGetValue(key, out UdpSocket? existing))
                return existing;

            UdpSocket? socket = null;
            bool registered = false;
            try
            {
                HostDatagram receive = (data, address, sourcePort) => ReceiveFromHost(guest, port, data, address, sourcePort);
                try
                {
                    socket = new UdpSocket(port, receive, _service._localAddress);
                }
                catch (SocketException error) when (error.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    Trace.TraceWarning($"Server UDP socket on port {port}: address in use, using random port instead");
                    socket = new UdpSocket(0, receive, _service._localAddress);
                }
                socket.Start();
                _sockets.Add(key, socket);
                registered = true;
                return socket;
            }
            catch (SocketException error)
            {
                Trace.TraceWarning($"Server UDP socket on port {port}: {error.Message}");
                return null;
            }
            finally
            {
                if (!registered)
                    socket?.Dispose();
            }
        }

        internal void Read()
        {
            foreach (UdpSocket socket in _sockets.Values)
                socket.Read();
        }

        private void ReceiveFromHost(PicoIp4 destination, ushort port, ReadOnlySpan<byte> data, uint address, ushort sourcePort)
        {
            PicoMessageInfo message = default;
            PicoDevice? device = _service._device;
            message.Device = device is null ? null : device.Identity;
            message.LocalAddress.Ipv4.Address = address;
            message.LocalPort = WirePort(sourcePort);
            fixed (byte* buffer = data)
            {
                int written = _operations.SendToExtended(_socket!, buffer, data.Length, &destination, WirePort(port), &message);
                if (written < data.Length)
                    Trace.TraceInformation($"error UDP sending to port {port}");
            }
        }

        private void PicoCallback(ushort events, PicoSocket socket)
        {
            if ((events & EventRead) != 0)
            {
                byte* buffer = stackalloc byte[1510];
                PicoMessageInfo message = default;
                while (true)
                {
                    ushort sourcePort = 0;
                    PicoIp4 sourceAddress = default;
                    int length = _operations.ReceiveFromExtended(socket, buffer, 1510, &sourceAddress, &sourcePort, &message);
                    if (length < 0)
                    {
                        Trace.TraceInformation("error UDP recv");
                        break;
                    }
                    if (length == 0 && sourcePort == 0 && sourceAddress.Address == 0)
                        break;
                    if (length == 0)
                        Trace.TraceWarning("Sending empty datagram");

                    Span<byte> data = new(buffer, length);
                    if (message.LocalPort == 0x2f2f && length >= 3 && data[0] == 0x20 && data[2] == 0x42)
                        RewriteDaytonaAddresses(data, _peer.Address, _service.PublicIp.Address);
                    else if (message.LocalPort == WirePort(47624))
                        _directPlay?.Invoke(data);

                    FindSocket(sourceAddress, WirePort(sourcePort))?.SendTo(data, message.LocalAddress.Ipv4.Address, WirePort(message.LocalPort));
                }
            }
            if ((events & EventDelete) != 0)
            {
                socket.Wakeup = null;
                _socket = null;
            }
        }

        public void Dispose()
        {
            try
            {
                foreach (UdpSocket socket in _sockets.Values)
                    socket.Dispose();
            }
            finally
            {
                _sockets.Clear();
                if (_socket is { } socket)
                {
                    try { _operations.Close(socket); }
                    finally
                    {
                        socket.Wakeup = null;
                        _socket = null;
                    }
                }
                _directPlay = null;
            }
        }
    }

    private static ushort WirePort(ushort port) => unchecked((ushort)IPAddress.HostToNetworkOrder((short)port));

    internal interface IPortMappings
    {
        bool IsInitialized { get; }
        bool AddPortMapping(ushort port, bool tcp);
    }

    internal sealed class DirectPlay(Action<ushort> openUdp, Func<ushort, IDisposable> openTcp, IPortMappings? mappings) : IDisposable
    {
        private ushort _port;
        private ushort _gamePort;
        private IDisposable? _acceptor;
        private Task? _pendingMapping;

        internal void ProcessOutPacket(ReadOnlySpan<byte> data)
        {
            if (!IsDirectPlay(data))
                return;

            ushort port = BinaryPrimitives.ReadUInt16BigEndian(data[6..]);
            if (port >= 2300 && port <= 2400 && port != _port)
            {
                Trace.TraceInformation($"DirectPlay4 local port is {port}");
                Stop();
                ForwardPorts(port, udpOnly: false);
                _port = port;
                openUdp(port);
                try
                {
                    _acceptor = openTcp(port);
                }
                catch (SocketException error)
                {
                    Trace.TraceWarning($"DirectPlay TCP socket on port {port}: {error.Message}");
                }
            }

            if (data.Length >= 0x74 && BinaryPrimitives.ReadUInt16LittleEndian(data[24..]) == 0x13)
            {
                ushort gamePort = BinaryPrimitives.ReadUInt16BigEndian(data[0x72..]);
                if (gamePort >= 2300 && gamePort <= 2400 && gamePort != _gamePort)
                {
                    ushort reportedPort = BinaryPrimitives.ReadUInt16LittleEndian(data[0x62..]);
                    if (reportedPort == _port)
                        Trace.TraceWarning($"DirectPlay4 AddForwardRequest expected port {_port} got {reportedPort}");
                    Trace.TraceInformation($"DirectPlay4 game port is {gamePort}");
                    ForwardPorts(gamePort, udpOnly: true);
                    _gamePort = gamePort;
                    openUdp(gamePort);
                }
            }
        }

        private static bool IsDirectPlay(ReadOnlySpan<byte> data) =>
            data.Length >= 24 && (data[2] & 0xf0) == 0xb0 && data[3] == 0xfa &&
            data.Slice(20, 4).SequenceEqual("play"u8);

        internal void Poll()
        {
            if (_acceptor is TcpAcceptor acceptor)
                acceptor.Poll();
        }

        private void ForwardPorts(ushort port, bool udpOnly)
        {
            if (mappings is { IsInitialized: true })
            {
                _pendingMapping?.GetAwaiter().GetResult();
                _pendingMapping = Task.Run(() =>
                {
                    if (!mappings.AddPortMapping(port, tcp: false))
                        Trace.TraceWarning($"UPNP AddPortMapping UDP {port} failed");
                    if (!udpOnly && !mappings.AddPortMapping(port, tcp: true))
                        Trace.TraceWarning($"UPNP AddPortMapping TCP {port} failed");
                });
            }
        }

        internal void Stop()
        {
            try { _acceptor?.Dispose(); }
            finally { _acceptor = null; }
        }

        public void Dispose()
        {
            try { Stop(); }
            finally
            {
                try { _pendingMapping?.GetAwaiter().GetResult(); }
                finally { _pendingMapping = null; }
            }
        }
    }

    internal static void RewriteDaytonaAddresses(Span<byte> data, uint peer, uint publicIp)
    {
        if (data[1] == 0x2b && data.Length >= 37 + sizeof(uint))
        {
            Span<byte> address = data[37..];
            if (BinaryPrimitives.ReadUInt32LittleEndian(address) == peer)
                BinaryPrimitives.WriteUInt32LittleEndian(address, publicIp);
        }
        else if (data[1] == 0x15 && data.Length >= 14 + sizeof(uint))
        {
            Span<byte> address = data[5..];
            if (BinaryPrimitives.ReadUInt32LittleEndian(address) == peer)
                BinaryPrimitives.WriteUInt32LittleEndian(address, publicIp);
            address = data[14..];
            if (BinaryPrimitives.ReadUInt32LittleEndian(address) == peer)
                BinaryPrimitives.WriteUInt32LittleEndian(address, publicIp);
        }
    }
}

internal static class PicoServiceDns
{
    internal static async Task ResolveAsync(IPEndPoint nameServer, string host, Action<PicoIp4> setAddress,
        CancellationToken cancellation, IPAddress? localAddress = null)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            if (localAddress is not null)
                socket.Bind(new IPEndPoint(localAddress, 0));
            var buffer = new byte[1024];
            int length = PicoHostDns.MakeQuery(buffer, host);
            await socket.SendToAsync(buffer.AsMemory(0, length), SocketFlags.None, nameServer, cancellation).ConfigureAwait(false);
            SocketReceiveFromResult result = await socket.ReceiveFromAsync(buffer.AsMemory(), SocketFlags.None,
                nameServer, cancellation).ConfigureAwait(false);
            PicoIp4 address = PicoHostDns.ParseResponse(buffer.AsSpan(0, result.ReceivedBytes));
            setAddress(address);
            Trace.WriteLine($"dns resolved: {new IPAddress(address.Address)} (using {result.RemoteEndPoint})");
        }
        catch (SocketException)
        {
        }
        finally
        {
            socket.Dispose();
        }
    }
}
