using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal delegate void PicoStackTimer(ulong timestamp, nint argument);

internal unsafe interface IPicoStackLayers : IPicoDeviceStack, IPicoUdpStack
#if PICO_SUPPORT_ETH
    , IPicoEthernetStack
#endif
{
#if PICO_SUPPORT_IPV4 && !PICO_SUPPORT_ETH
    PicoProtocol Ipv4 { get; }
    bool IsIpv4Broadcast(uint address);
    bool IsIpv4Multicast(uint address);
#endif
#if PICO_SUPPORT_IPV6 && !PICO_SUPPORT_ETH
    PicoProtocol Ipv6 { get; }
    bool IsIpv6Multicast(byte* address);
#endif
#if PICO_SUPPORT_IPV4
    bool FindIpv4Link(PicoIp4 address);
#endif
#if PICO_SUPPORT_IPV6
    bool IsIpv6Unspecified(byte* address);
    int CompareIpv6(PicoIp6* first, PicoIp6* second);
#endif
#if PICO_SUPPORT_802154 || PICO_SUPPORT_6LOWPAN
    PicoProtocol LowpanLink { get; }
    PicoProtocol Lowpan { get; }
#endif
    PicoProtocol? GetTransport(byte number);
#if PICO_SUPPORT_ICMP4
    void Icmp4PortUnreachable(PicoFrame* frame);
    void Icmp4ProtocolUnreachable(PicoFrame* frame);
    void Icmp4DestinationUnreachable(PicoFrame* frame);
    void Icmp4TtlExpired(PicoFrame* frame);
    void Icmp4FragmentExpired(PicoFrame* frame);
    void Icmp4PacketTooBig(PicoFrame* frame);
#endif
#if PICO_SUPPORT_ICMP6
    void Icmp6PortUnreachable(PicoFrame* frame);
    void Icmp6ProtocolUnreachable(PicoFrame* frame);
    void Icmp6DestinationUnreachable(PicoFrame* frame);
    void Icmp6TtlExpired(PicoFrame* frame);
    void Icmp6FragmentExpired(PicoFrame* frame);
    void Icmp6PacketTooBig(PicoFrame* frame);
#endif
    ulong TimeMilliseconds();
    int LoopSockets(int score);
    int DestroyTree(PicoTree tree, PicoTreeDeleteKey delete);
    void Idle();
#if PICO_SUPPORT_DNS_CLIENT
    void InitializeDnsClient();
    void DeinitializeDnsClient();
#endif
#if PICO_SUPPORT_ETH && PICO_SUPPORT_IPV4
    void InitializeArp();
    void DeinitializeArp();
#endif
#if PICO_SUPPORT_IPV6
    void InitializeIpv6NeighborDiscovery();
#endif
#if PICO_SUPPORT_OLSR
    void InitializeOlsr();
#endif
#if PICO_SUPPORT_AODV
    void InitializeAodv();
#endif
#if PICO_SUPPORT_6LOWPAN
    int InitializeLowpan();
#endif
    void DeinitializeDhcpServer();
    void DeinitializePpp();
    void DeinitializeIcmp4();
    void DeinitializeFragments();
    void DeinitializeSockets();
    void DeinitializeTcp();
}

internal sealed unsafe class PicoStack : IPicoDeviceStack, IPicoUdpStack
#if PICO_SUPPORT_ETH
    , IPicoEthernetStack
#endif
{
    private readonly IPicoStackLayers _layers;
    internal ulong TimeMilliseconds() => _layers.TimeMilliseconds();

#if DEBUG_PPP
    internal uint DiagnosticTimeMilliseconds => unchecked((uint)_layers.TimeMilliseconds());
#endif
    private uint _randomSeed;

    internal PicoDeviceRegistry Devices { get; }
    internal PicoUdp Udp { get; }
    internal PicoProtocolScheduler Protocols { get; }
#if PICO_SUPPORT_ETH
    internal PicoEthernet Ethernet { get; }
#endif

    internal PicoStack(IPicoStackLayers layers)
    {
        _layers = layers;
        Devices = new PicoDeviceRegistry(this);
        Udp = new PicoUdp(this);
        Protocols = new PicoProtocolScheduler(error => ((IPicoDeviceStack)this).SetError((PicoError)error), layers.DestroyTree);
#if PICO_SUPPORT_ETH
        Ethernet = new PicoEthernet(this);
#endif
    }

    internal int Initialize()
    {
        bool initialized = false;
        try
        {
            int result = InitializeCore();
            initialized = result == 0;
            return result;
        }
        finally
        {
            if (!initialized)
                Udp.UnbindProtocol();
        }
    }

    private int InitializeCore()
    {
#if PICO_SUPPORT_ETH
        Protocols.Initialize(Ethernet.Protocol);
#endif
#if PICO_SUPPORT_6LOWPAN
        Protocols.Initialize(_layers.Lowpan);
        Protocols.Initialize(_layers.LowpanLink);
#endif
#if PICO_SUPPORT_IPV4
        Protocols.Initialize(_layers.Ipv4);
#endif
#if PICO_SUPPORT_IPV6
        Protocols.Initialize(_layers.Ipv6);
#endif
#if PICO_SUPPORT_ICMP4
        Protocols.Initialize(_layers.GetTransport(1));
#endif
#if PICO_SUPPORT_ICMP6
        Protocols.Initialize(_layers.GetTransport(58));
#endif
#if PICO_SUPPORT_IGMP && PICO_SUPPORT_MCAST
        Protocols.Initialize(_layers.GetTransport(2));
#endif
#if PICO_SUPPORT_UDP
        Protocols.Initialize(Udp.BindProtocol());
#endif
#if PICO_SUPPORT_TCP
        Protocols.Initialize(_layers.GetTransport(6));
#endif
#if PICO_SUPPORT_DNS_CLIENT
        _layers.InitializeDnsClient();
#endif
        FeedRandom(123456);

        try
        {
            _timers = [default];
        }
        catch (OutOfMemoryException)
        {
            return -1;
        }

#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_ETH
        _layers.InitializeArp();
#endif
#if PICO_SUPPORT_IPV6
        _layers.InitializeIpv6NeighborDiscovery();
#endif
#if PICO_SUPPORT_OLSR
        _layers.InitializeOlsr();
#endif
#if PICO_SUPPORT_AODV
        _layers.InitializeAodv();
#endif
#if PICO_SUPPORT_6LOWPAN
        if (_layers.InitializeLowpan() != 0)
            return -1;
#endif
        Tick();
        Tick();
        Tick();
        return 0;
    }

    private const int StageCount = 11;
    private const int HistoryCount = 4;
    private const int DefaultScore = 32;
    private const int MinimumScore = 32;
    private const int MaximumScore = 128;
    private const int MaximumLoopScore = MaximumScore << 3;
    private const int MaxTimers = 50;
    private const int MaxTimerBlockBytes = 1600;
    private const int MaxTimerBlocks = 16;

    private readonly record struct TimerEntry(ulong Expires, uint Id, uint Hash, PicoStackTimer? Callback, nint Argument);

    private readonly int[] _scores = [DefaultScore, DefaultScore, DefaultScore, DefaultScore, DefaultScore, DefaultScore,
        DefaultScore, DefaultScore, DefaultScore, DefaultScore, DefaultScore];
    private readonly int[] _scoreIndices = new int[StageCount];
    private readonly int[,] _scoreHistory = new int[StageCount, HistoryCount];
    private readonly int[] _remaining = new int[StageCount];
    private List<TimerEntry> _timers = null!;
    private uint _nextTimerId;

    internal uint AddTimer(ulong delay, PicoStackTimer? callback, nint argument) =>
        AddTimerHashed(delay, callback, argument, 0);

    internal uint AddTimerHashed(ulong delay, PicoStackTimer? callback, nint argument, uint hash)
    {
        if (_nextTimerId == 0)
            _nextTimerId++;

        uint id = _nextTimerId++;
        var entry = new TimerEntry(unchecked(_layers.TimeMilliseconds() + delay), id, hash, callback, argument);
        int maxElements = MaxTimerBlockBytes / (16 + IntPtr.Size) * MaxTimerBlocks;
        if (_timers.Count >= maxElements)
            return TimerInsertionFailed(id);

        int index = _timers.Count;
        try
        {
            _timers.Add(default);
        }
        catch (OutOfMemoryException)
        {
            return TimerInsertionFailed(id);
        }

        while (index > 1 && _timers[index / 2].Expires > entry.Expires)
        {
            _timers[index] = _timers[index / 2];
            index /= 2;
        }
        _timers[index] = entry;

        if (_timers.Count - 1 > MaxTimers)
            Debug.WriteLine($"Warning: I have {_timers.Count - 1} timers");
        return id;
    }

    private uint TimerInsertionFailed(uint id)
    {
        Debug.WriteLine($"Error: failed to insert timer(ID {id}) into heap");
        ((IPicoDeviceStack)this).SetError(PicoError.OutOfMemory);
        return 0;
    }

    internal void CancelTimer(uint id)
    {
        if (id == 0 || _timers is null)
            return;
        for (int i = 1; i < _timers.Count; i++)
        {
            TimerEntry entry = _timers[i];
            if (entry.Id == id)
            {
                _timers[i] = entry with { Id = 0, Callback = null, Argument = 0 };
                break;
            }
        }
    }

    internal void CancelTimersByHash(uint hash)
    {
        if (hash == 0)
            return;
        for (int i = 1; i < _timers.Count; i++)
        {
            TimerEntry entry = _timers[i];
            if (entry.Hash == hash && entry.Id != 0)
                _timers[i] = entry with { Id = 0, Callback = null, Argument = 0 };
        }
    }

    private void CancelAllTimers()
    {
        for (int i = 1; i < _timers.Count; i++)
        {
            TimerEntry entry = _timers[i];
            if (entry.Id != 0)
                _timers[i] = entry with { Id = 0, Callback = null, Argument = 0 };
        }
    }

    private void RemoveFirstTimer()
    {
        TimerEntry last = _timers[^1];
        _timers.RemoveAt(_timers.Count - 1);
        if (_timers.Count == 1)
            return;

        int index = 1;
        while (index * 2 < _timers.Count)
        {
            int child = index * 2;
            if (child + 1 < _timers.Count && _timers[child + 1].Expires < _timers[child].Expires)
                child++;
            if (last.Expires <= _timers[child].Expires)
                break;
            _timers[index] = _timers[child];
            index = child;
        }
        _timers[index] = last;
    }

    private void CheckTimers()
    {
        ulong now = _layers.TimeMilliseconds();
        PicoConstants.Tick = now;
        while (_timers.Count > 1 && _timers[1].Expires < now)
        {
            TimerEntry entry = _timers[1];
            entry.Callback?.Invoke(now, entry.Argument);
            RemoveFirstTimer();
        }
    }

    internal static int CompareSequence(uint a, uint b)
    {
        const uint threshold = uint.MaxValue >> 1;
        if (a > b)
            return a - b > threshold ? unchecked(-(int)(b - a)) : unchecked((int)(a - b));
        if (a < b)
            return b - a > threshold ? unchecked((int)(a - b)) : unchecked(-(int)(b - a));
        return 0;
    }

    private void CalculateScores()
    {
        int total = 0;
        for (int i = 0; i < StageCount; i++)
        {
            int score = _scores[i];
            int remaining = _remaining[i];
            if (remaining > score)
                continue;

            if (_scoreIndices[i] >= HistoryCount)
                _scoreIndices[i] = 0;
            _scoreHistory[i, _scoreIndices[i]++] = score - remaining;

            if (remaining < score)
            {
                if (remaining == 0 && score * 2 <= MaximumScore && total + score * 2 < MaximumLoopScore)
                {
                    _scores[i] *= 2;
                    total += _scores[i];
                    continue;
                }

                int average = SumHistory(i) / 4;
                if (average > score - score / 4 && score * 2 <= MaximumScore && total + score / 2 < MaximumLoopScore)
                    _scores[i] *= 2;
                else if (average < score / 4 && score / 2 >= MinimumScore)
                    _scores[i] /= 2;
                total += _scores[i];
            }
            else if (SumHistory(i) / 2 == 0 && score / 2 >= MinimumScore)
            {
                _scores[i] /= 2;
                total += _scores[i];
                for (int j = 0; j < HistoryCount; j++)
                    _scoreHistory[i, j] = _scores[i];
            }
        }
    }

    private int SumHistory(int stage)
    {
        int sum = 0;
        for (int i = 0; i < HistoryCount; i++)
            sum += _scoreHistory[stage, i];
        return sum;
    }

    internal void Tick()
    {
        const int input = PicoProtocolScheduler.DirectionIn;
        const int output = PicoProtocolScheduler.DirectionOut;
        CheckTimers();

        _remaining[0] = Devices.Loop(_scores[0], input);
        FeedRandom(unchecked((uint)_remaining[0]));
        _remaining[1] = Protocols.DatalinkLoop(_scores[1], input);
        FeedRandom(unchecked((uint)_remaining[1]));
        _remaining[2] = Protocols.NetworkLoop(_scores[2], input);
        FeedRandom(unchecked((uint)_remaining[2]));
        _remaining[3] = Protocols.TransportLoop(_scores[3], input);
        FeedRandom(unchecked((uint)_remaining[3]));

        _remaining[5] = _scores[5];
#if (PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6) && (PICO_SUPPORT_TCP || PICO_SUPPORT_UDP)
        _remaining[5] = _layers.LoopSockets(_scores[5]);
        FeedRandom(unchecked((uint)_remaining[5]));
#endif

        _remaining[4] = Protocols.SocketLoop(_scores[4], input);
        FeedRandom(unchecked((uint)_remaining[4]));
        _remaining[6] = Protocols.SocketLoop(_scores[6], output);
        FeedRandom(unchecked((uint)_remaining[6]));
        _remaining[7] = Protocols.TransportLoop(_scores[7], output);
        FeedRandom(unchecked((uint)_remaining[7]));
        _remaining[8] = Protocols.NetworkLoop(_scores[8], output);
        FeedRandom(unchecked((uint)_remaining[8]));
        _remaining[9] = Protocols.DatalinkLoop(_scores[9], output);
        FeedRandom(unchecked((uint)_remaining[9]));
        _remaining[10] = Devices.Loop(_scores[10], output);
        FeedRandom(unchecked((uint)_remaining[10]));
        CalculateScores();
    }

    internal void Loop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            Tick();
            _layers.Idle();
        }
    }

    internal void Deinitialize()
    {
        try
        {
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_ETH
            _layers.DeinitializeArp();
#endif
            _layers.DeinitializeDhcpServer();

            if (_timers is not null)
            {
                CancelAllTimers();
                _timers = null!;
            }

#if PICO_SUPPORT_DNS_CLIENT
            _layers.DeinitializeDnsClient();
#endif
            _layers.DeinitializePpp();
            _layers.DeinitializeIcmp4();
            _layers.DeinitializeFragments();
            _layers.DeinitializeSockets();
            _layers.DeinitializeTcp();
            Protocols.Deinitialize();
        }
        finally
        {
            Udp.UnbindProtocol();
        }
    }

    internal void FeedRandom(uint value)
    {
        if (value == 0)
            return;
        _randomSeed = unchecked(_randomSeed * 1664525);
        _randomSeed += 1013904223;
        _randomSeed ^= ~value;
    }

    internal uint Random()
    {
        FeedRandom(unchecked((uint)PicoConstants.Tick));
        return _randomSeed;
    }

    internal int ReceiveTransport(PicoFrame* frame, byte protocol) =>
        ReceiveTransport(frame, protocol, out _);

    internal int ReceiveTransport(PicoFrame* frame, byte protocol, out bool discarded)
    {
        discarded = false;
        PicoProtocol? receiver = protocol switch
        {
#if PICO_SUPPORT_ICMP4
            1 => _layers.GetTransport(protocol),
#endif
#if PICO_SUPPORT_IGMP && PICO_SUPPORT_MCAST
            2 => _layers.GetTransport(protocol),
#endif
#if PICO_SUPPORT_TCP
            6 => _layers.GetTransport(protocol),
#endif
#if PICO_SUPPORT_UDP
            17 => PicoUdp.Protocol,
#endif
#if PICO_SUPPORT_ICMP6
            58 => _layers.GetTransport(protocol),
#endif
            _ => null,
        };
        if (receiver is not null)
            return receiver.Input.Enqueue(frame);

        Debug.WriteLine($"pkt: no such protocol ({protocol})");
        NotifyProtocolUnreachable(frame);
        PicoFrameOperations.Discard(frame);
        discarded = true;
        return -1;
    }

    internal int ReceiveNetwork(PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame))
        {
            _layers.Ipv4.Input.Enqueue(frame);
            return unchecked((int)frame->BufferLength);
        }
#endif
#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
        {
            _layers.Ipv6.Input.Enqueue(frame);
            return unchecked((int)frame->BufferLength);
        }
#endif
        Debug.WriteLine("Network not found.");
        PicoFrameOperations.Discard(frame);
        return -1;
    }

    internal int SendNetwork(PicoFrame* frame)
    {
        PicoProtocol? network = frame == null || frame->Socket == null
            ? null
            : _layers.ResolveSocket(frame->Socket).Network;
        if (network is null)
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }
        return network.Push(network, frame);
    }

    private const int Ipv4SourceOffset = 12;
    private const int Ipv4DestinationOffset = 16;
    private const int Ipv6SourceOffset = 8;
    private const int Ipv6DestinationOffset = 24;
    private const ushort ProtocolIpv4 = 0;
    private const ushort ProtocolIpv6 = 41;

    internal static void ToLowercase(byte* text)
    {
        if (text == null)
            return;

        for (int i = 0; text[i] != 0; i++)
        {
            if (text[i] >= (byte)'A' && text[i] <= (byte)'Z')
                text[i] = (byte)(text[i] + ('a' - 'A'));
        }
    }

    internal int NotifySocketUnreachable(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4PortUnreachable(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6PortUnreachable(frame);
#endif
        return 0;
    }

    internal int NotifyProtocolUnreachable(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4ProtocolUnreachable(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6ProtocolUnreachable(frame);
#endif
        return 0;
    }

    internal int NotifyDestinationUnreachable(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4DestinationUnreachable(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6DestinationUnreachable(frame);
#endif
        return 0;
    }

    internal int NotifyTtlExpired(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4TtlExpired(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6TtlExpired(frame);
#endif
        return 0;
    }

    internal int NotifyFragmentExpired(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4FragmentExpired(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6FragmentExpired(frame);
#endif
        return 0;
    }

    internal int NotifyPacketTooBig(PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4
        if (PicoProtocol.IsIpv4(frame))
            _layers.Icmp4PacketTooBig(frame);
#endif
#if PICO_SUPPORT_ICMP6
        if (PicoProtocol.IsIpv6(frame))
            _layers.Icmp6PacketTooBig(frame);
#endif
        return 0;
    }

    internal bool SourceIsLocal(PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame))
        {
            var source = (PicoIp4*)(frame->NetworkHeader + Ipv4SourceOffset);
            return source->Address == PicoConstants.Ipv4Any || _layers.FindIpv4Link(*source);
        }
#endif
#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
        {
            var source = (PicoIp6*)(frame->NetworkHeader + Ipv6SourceOffset);
            return _layers.IsIpv6Unspecified(source->Address) || _layers.FindIpv6Link(*source) is not null;
        }
#endif
        return false;
    }

    internal static void StoreNetworkOrigin(void* destination, PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame))
            *(PicoIp4*)destination = *(PicoIp4*)(frame->NetworkHeader + Ipv4SourceOffset);
#endif
#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
            NativeMemory.Copy(frame->NetworkHeader + Ipv6SourceOffset, destination, PicoConstants.Ipv6Size);
#endif
    }

    internal int CompareAddress(PicoAddress* first, PicoAddress* second, ushort protocol)
    {
#if PICO_SUPPORT_IPV6
        if (protocol == ProtocolIpv6)
            return _layers.CompareIpv6(&first->Ipv6, &second->Ipv6);
#endif
#if PICO_SUPPORT_IPV4
        if (protocol == ProtocolIpv4)
            return first->Ipv4.Address.CompareTo(second->Ipv4.Address);
#endif
        return 0;
    }

    internal bool DestinationIsUnicast(PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame))
        {
            uint destination = ((PicoIp4*)(frame->NetworkHeader + Ipv4DestinationOffset))->Address;
            return !_layers.IsIpv4Multicast(destination) && !_layers.IsIpv4Broadcast(destination);
        }
#endif
#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
        {
            byte* destination = frame->NetworkHeader + Ipv6DestinationOffset;
            return !_layers.IsIpv6Multicast(destination) && !_layers.IsIpv6Unspecified(destination);
        }
#endif
        return false;
    }

    internal int ReceiveDatalink(PicoFrame* frame)
    {
        PicoDevice device = PicoDevice.FromIdentity(frame->Device);
        if (device.Ethernet != null)
        {
            switch (device.Mode)
            {
#if PICO_SUPPORT_802154
                case PicoLinkLayerMode.Ieee802154:
                    frame->DatalinkHeader = frame->Buffer;
                    return _layers.LowpanLink.Input.Enqueue(frame);
#endif
                default:
#if PICO_SUPPORT_ETH
                    frame->DatalinkHeader = frame->Buffer;
                    return Ethernet.Protocol.Input.Enqueue(frame);
#else
                    return -1;
#endif
            }
        }

        frame->NetworkHeader = frame->Buffer;
        ReceiveNetwork(frame);
        return 0;
    }

    internal int SendDatalink(PicoFrame* frame)
    {
        PicoDevice device = PicoDevice.FromIdentity(frame->Device);
        if (device.Ethernet != null)
        {
            switch (device.Mode)
            {
#if PICO_SUPPORT_802154
                case PicoLinkLayerMode.Ieee802154:
                    return _layers.Lowpan.Output.Enqueue(frame);
#endif
                default:
#if PICO_SUPPORT_ETH
                    return Ethernet.Protocol.Output.Enqueue(frame);
#else
                    return -1;
#endif
            }
        }
        return SendToDevice(frame);
    }

    internal PicoFrame* ReceiveNewFrame(PicoDevice device, byte* buffer, uint length)
    {
        if (length == 0)
            return null;

        PicoFrame* frame = PicoFrameOperations.Allocate(length);
        if (frame == null)
        {
            Debug.WriteLine("Cannot alloc incoming frame!");
            return null;
        }

        frame->Device = device.Identity;
        frame->Start = frame->Buffer;
        frame->Length = frame->BufferLength;
        FeedFrameRandom(frame);
        NativeMemory.Copy(buffer, frame->Buffer, length);
        return frame;
    }

    internal int Receive(PicoDevice device, byte* buffer, uint length)
    {
        PicoFrame* frame = ReceiveNewFrame(device, buffer, length);
        if (frame == null)
            return -1;
        int result = device.Input!.Enqueue(frame);
        if (result <= 0)
            PicoFrameOperations.Discard(frame);
        return result;
    }

    private static int ReceiveZeroCopy(PicoDevice device, byte* buffer, uint length, bool external, delegate*<byte*, void> notifyFree)
    {
        if (length == 0)
            return -1;

        PicoFrame* frame = PicoFrameOperations.AllocateSkeleton(length, external);
        if (frame == null)
        {
            Debug.WriteLine("Cannot alloc incoming frame!");
            return -1;
        }
        if (PicoFrameOperations.SetSkeletonBuffer(frame, buffer) < 0)
        {
            Debug.WriteLine("Invalid zero-copy buffer!");
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        if (notifyFree != null)
            frame->NotifyFree = notifyFree;
        frame->Device = device.Identity;
        int result = device.Input!.Enqueue(frame);
        if (result <= 0)
            PicoFrameOperations.Discard(frame);
        return result;
    }

    internal static int ReceiveZeroCopy(PicoDevice device, byte* buffer, uint length) =>
        ReceiveZeroCopy(device, buffer, length, false, null);

    internal static int ReceiveExternal(PicoDevice device, byte* buffer, uint length) =>
        ReceiveZeroCopy(device, buffer, length, true, null);

    internal static int ReceiveExternal(PicoDevice device, byte* buffer, uint length, delegate*<byte*, void> notifyFree) =>
        ReceiveZeroCopy(device, buffer, length, true, notifyFree);

    internal int SendToDevice(PicoFrame* frame)
    {
        if (frame->Device == null)
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        FeedFrameRandom(frame);
        return PicoDevice.FromIdentity(frame->Device).Output!.Enqueue(frame);
    }

    private void FeedFrameRandom(PicoFrame* frame)
    {
        if (frame->Length > 8)
        {
            uint offset = (frame->BufferLength >> 2) << 1;
            offset -= offset % 4;
            FeedRandom(Unsafe.ReadUnaligned<uint>(frame->Buffer + offset));
        }
    }

    void IPicoDeviceStack.SetError(PicoError error) => ((IPicoDeviceStack)_layers).SetError(error);
    void IPicoDeviceStack.ReceiveDatalink(PicoFrame* frame) => ReceiveDatalink(frame);
#if PICO_SUPPORT_IPV4
    void IPicoDeviceStack.CleanupIpv4Links(PicoDevice device) => _layers.CleanupIpv4Links(device);
#endif
#if PICO_SUPPORT_IPV6
    void IPicoDeviceStack.CleanupIpv6Links(PicoDevice device) => _layers.CleanupIpv6Links(device);
    uint IPicoDeviceStack.Random() => Random();
    void IPicoDeviceStack.FeedRandom(uint value) => FeedRandom(value);
    object? IPicoDeviceStack.FindIpv6Link(PicoIp6 address) => _layers.FindIpv6Link(address);
    object? IPicoDeviceStack.AddIpv6Link(PicoDevice device, PicoIp6 address, PicoIp6 mask) => _layers.AddIpv6Link(device, address, mask);
    void IPicoDeviceStack.SolicitRouter(PicoDevice device, PicoIp6 address) => _layers.SolicitRouter(device, address);
#if PICO_SUPPORT_6LOWPAN
    object? IPicoDeviceStack.AddIpv6LinkWithoutDad(PicoDevice device, PicoIp6 addr, PicoIp6 mask) => _layers.AddIpv6LinkWithoutDad(device, addr, mask);
    bool IPicoDeviceStack.IsIpv6LinkLocal(PicoIp6 address) => _layers.IsIpv6LinkLocal(address);
    void IPicoDeviceStack.StartLowpanSolicitation(object link) => _layers.StartLowpanSolicitation(link);
    void IPicoDeviceStack.RegisterLowpanLink(object link) => _layers.RegisterLowpanLink(link);
    int IPicoDeviceStack.SendLowpan(PicoDevice device, PicoFrame* frame) => _layers.SendLowpan(device, frame);
#endif
#endif

    PicoSocket IPicoUdpStack.ResolveSocket(void* socket) => _layers.ResolveSocket(socket);
    int IPicoUdpStack.ProcessTransportInput(PicoProtocol protocol, PicoFrame* frame) => _layers.ProcessTransportInput(protocol, frame);
    int IPicoUdpStack.SendNetwork(PicoFrame* frame) => SendNetwork(frame);
    void IPicoUdpStack.StoreNetworkOrigin(void* destination, PicoFrame* frame) => StoreNetworkOrigin(destination, frame);

#if PICO_SUPPORT_ETH
#if PICO_SUPPORT_IPV4
    PicoProtocol IPicoEthernetStack.Ipv4 => _layers.Ipv4;
    bool IPicoEthernetStack.IsIpv4Broadcast(uint address) => _layers.IsIpv4Broadcast(address);
    bool IPicoEthernetStack.IsIpv4Multicast(uint address) => _layers.IsIpv4Multicast(address);
    int IPicoEthernetStack.ArpReceive(PicoFrame* frame) => _layers.ArpReceive(frame);
    PicoEth* IPicoEthernetStack.ArpGet(PicoFrame* frame) => _layers.ArpGet(frame);
    void IPicoEthernetStack.ArpPostpone(PicoFrame* frame) => _layers.ArpPostpone(frame);
    void IPicoEthernetStack.Icmp4ParameterProblem(PicoFrame* frame, ushort offset) => _layers.Icmp4ParameterProblem(frame, offset);
#endif
#if PICO_SUPPORT_IPV6
    PicoProtocol IPicoEthernetStack.Ipv6 => _layers.Ipv6;
    bool IPicoEthernetStack.IsIpv6Multicast(byte* addr) => _layers.IsIpv6Multicast(addr);
    PicoEth* IPicoEthernetStack.Ipv6GetNeighbor(PicoFrame* frame) => _layers.Ipv6GetNeighbor(frame);
    void IPicoEthernetStack.Ipv6Postpone(PicoFrame* frame) => _layers.Ipv6Postpone(frame);
#endif
    uint IPicoEthernetStack.DeviceOverhead(void* device) => PicoDevice.FromIdentity(device).Overhead;
    PicoEth* IPicoEthernetStack.DeviceMac(void* device) => &PicoDevice.FromIdentity(device).Ethernet->Mac;
    int IPicoEthernetStack.DeviceBroadcast(PicoFrame* frame) => Devices.Broadcast(frame);
    int IPicoEthernetStack.SendToDevice(PicoFrame* frame) => SendToDevice(frame);
    void IPicoEthernetStack.SetError(PicoError error) => ((IPicoEthernetStack)_layers).SetError(error);
#endif
}
