using System.Buffers.Binary;
using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoIcmp4Constants;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoIcmp4
{
    private const byte ProtocolNumber = PicoAddressing.ProtocolIcmp4;
    private static readonly PicoQueue InputQueue = new();
    private static readonly PicoQueue OutputQueue = new();
    private static PicoIcmp4? _active;
    private static bool _firstPacket = true;
    private static ushort _lastIdentifier;
    private static ushort _lastSequence;
    internal static readonly PicoProtocol Protocol = CreateProtocol();

    private readonly IPicoIpv4Protocol _ipv4;
    private readonly Action<PicoError> _setError;
#if PICO_SUPPORT_PING
    private readonly PicoStack _stack;
    private readonly PicoTreeDestroy _destroyTree;
    private static PicoError _treeError;
    private static ushort _nextIdentifier = 0x91c0;
    private static readonly PicoTree Pings = new(CompareCookies, error => _treeError = (PicoError)error);
#endif

    internal PicoIcmp4(IPicoIpv4Protocol ipv4, Action<PicoError> setError
#if PICO_SUPPORT_PING
        , PicoStack stack, PicoTreeDestroy destroyTree
#endif
        )
    {
        _ipv4 = ipv4;
        _setError = setError;
#if PICO_SUPPORT_PING
        _stack = stack;
        _destroyTree = destroyTree;
#endif
    }

    internal PicoProtocol BindProtocol()
    {
        _active = this;
        return Protocol;
    }

    private static PicoProtocol CreateProtocol()
    {
        var protocol = new PicoProtocol
        {
            Number = ProtocolNumber,
            Layer = PicoProtocolLayer.Transport,
            ProcessInput = static (self, frame) => _active!.ProcessInput(self, frame),
            ProcessOutput = ProcessOutput,
            Input = InputQueue,
            Output = OutputQueue,
        };
        "icmp4"u8.CopyTo(protocol.Name);
        return protocol;
    }

    private int Checksum(PicoFrame* frame)
    {
        var header = (PicoIcmp4Header*)frame->TransportHeader;
        if (header == null)
        {
            _setError(PicoError.Invalid);
            return -1;
        }

        header->Checksum = 0;
        header->Checksum = ReverseWire(PicoFrameOperations.Checksum(header, frame->TransportLength));
        return 0;
    }

    private int ProcessInput(PicoProtocol self, PicoFrame* frame)
    {
        var header = (PicoIcmp4Header*)frame->TransportHeader;
        if (header->Type == PICO_ICMP_ECHO)
        {
            header->Type = PICO_ICMP_ECHOREPLY;
            if (frame->Device != null && PicoDevice.FromIdentity(frame->Device).Ethernet != null)
                frame->Length -= PicoEthernetHeader.Size;

            _firstPacket = false;
            _lastIdentifier = header->Header.Identifier;
            _lastSequence = header->Header.Sequence;
            Checksum(frame);
            frame->LocalIp = ((PicoIpv4Header*)frame->NetworkHeader)->Destination;
            _ipv4.Rebound(frame);
        }
        else if (header->Type == PICO_ICMP_UNREACH)
        {
            frame->NetworkHeader = frame->TransportHeader + PICO_ICMPHDR_UN_SIZE;
            _ipv4.Unreachable(frame, header->Code);
        }
        else
        {
#if PICO_SUPPORT_PING
            if (header->Type == PICO_ICMP_ECHOREPLY)
                ReceivePingReply(frame);
#endif
            PicoFrameOperations.Discard(frame);
        }

        return 0;
    }

    private static int ProcessOutput(PicoProtocol self, PicoFrame* frame)
    {
        Debug.WriteLine("Called pico_icmp4_process_out");
        return 0;
    }

    private int Notify(PicoFrame* frame, byte type, byte code)
    {
        if (frame == null)
        {
            _setError(PicoError.Invalid);
            return -1;
        }

        var info = (PicoIpv4Header*)frame->NetworkHeader;
        ushort totalLength = ReverseWire(info->Length);
        if (totalLength < sizeof(PicoIpv4Header))
            return -1;
        if (totalLength > sizeof(PicoIpv4Header) + 8)
            totalLength = (ushort)(sizeof(PicoIpv4Header) + 8);

        PicoProtocol ipv4 = _ipv4.Protocol;
        PicoFrame* reply = ipv4.Allocate(ipv4, frame->Device, (ushort)(totalLength + PICO_ICMPHDR_UN_SIZE));
        var header = (PicoIcmp4Header*)reply->TransportHeader;
        header->Type = type;
        header->Code = code;
        header->Header.PathMtu = ReverseWire(1500);
        header->Header.PathMtuReserved = 0;
        reply->TransportLength = (ushort)(totalLength + PICO_ICMPHDR_UN_SIZE);
        reply->Payload = reply->TransportHeader + PICO_ICMPHDR_UN_SIZE;
        new ReadOnlySpan<byte>(frame->NetworkHeader, totalLength).CopyTo(new Span<byte>(reply->Payload, totalLength));
        Checksum(reply);
        _ipv4.PushFrame(reply, &info->Source, ProtocolNumber);
        return 0;
    }

    internal partial int PortUnreachable(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_UNREACH, PICO_ICMP_UNREACH_PORT);

    internal partial int ProtocolUnreachable(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_UNREACH, PICO_ICMP_UNREACH_PROTOCOL);

    internal partial int DestinationUnreachable(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_UNREACH, PICO_ICMP_UNREACH_HOST);

    internal partial int TtlExpired(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_TIME_EXCEEDED, PICO_ICMP_TIMXCEED_INTRANS);

    internal partial int FragmentExpired(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_TIME_EXCEEDED, PICO_ICMP_TIMXCEED_REASS);

    internal partial int MtuExceeded(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_UNREACH, PICO_ICMP_UNREACH_NEEDFRAG);

#if PICO_SUPPORT_ICMP4
    internal partial int PacketFiltered(PicoFrame* frame) =>
        Notify(frame, PICO_ICMP_UNREACH, PICO_ICMP_UNREACH_FILTER_PROHIB);

    internal partial int ParameterProblem(PicoFrame* frame, byte code) =>
        Notify(frame, PICO_ICMP_PARAMPROB, code);
#endif

#if PICO_SUPPORT_PING
    private sealed class Cookie
    {
        internal PicoIp4 Destination;
        internal ushort Error;
        internal ushort Identifier;
        internal ushort Sequence;
        internal ushort Size;
        internal int Count;
        internal ulong Timestamp;
        internal int Interval;
        internal int Timeout;
        internal PicoIcmp4PingCallback? Callback;

        internal Cookie Copy() => (Cookie)MemberwiseClone();
    }

    private static int CompareCookies(object first, object second)
    {
        var left = (Cookie)first;
        var right = (Cookie)second;
        int identifierOrder = left.Identifier.CompareTo(right.Identifier);
        return identifierOrder != 0 ? identifierOrder : left.Sequence - right.Sequence;
    }

    private sbyte SendEcho(Cookie cookie)
    {
        PicoIp4 destination = cookie.Destination;
        PicoDevice? device = _ipv4.FindSourceDevice(&destination);
        if (device is null || cookie.Size > PICO_ICMP_MAXCOOKIE)
            return -1;

        PicoProtocol ipv4 = _ipv4.Protocol;
        ushort length = (ushort)(PICO_ICMPHDR_UN_SIZE + cookie.Size);
        PicoFrame* echo = ipv4.Allocate(ipv4, device.Identity, length);
        if (echo == null)
            return -1;

        var header = (PicoIcmp4Header*)echo->TransportHeader;
        header->Type = PICO_ICMP_ECHO;
        header->Code = 0;
        header->Header.Identifier = ReverseWire(cookie.Identifier);
        header->Header.Sequence = ReverseWire(cookie.Sequence);
        echo->TransportLength = length;
        echo->Payload = echo->TransportHeader + PICO_ICMPHDR_UN_SIZE;
        echo->PayloadLength = cookie.Size;
        Checksum(echo);
        _ipv4.PushFrame(echo, &destination, ProtocolNumber);
        return 0;
    }

    private static void PingTimeout(Cookie cookie)
    {
        if (Pings.FindKey(cookie) is null)
            return;

        if (cookie.Error == PICO_PING_ERR_PENDING)
        {
            PicoIcmp4Stats stats = new()
            {
                Destination = cookie.Destination,
                Sequence = cookie.Sequence,
                Size = cookie.Size,
                Time = 0,
                Error = PICO_PING_ERR_TIMEOUT,
            };
            Debug.WriteLine(" ---- Ping timeout!!!");
            cookie.Callback!(&stats);
        }

        Pings.Delete(cookie);
    }

    private int SendPing(Cookie cookie)
    {
        SendEcho(cookie);
        cookie.Timestamp = PicoConstants.Tick;
        uint timer = _stack.AddTimer(unchecked((uint)cookie.Timeout), (_, _) => PingTimeout(cookie), 0);
        if (timer != 0)
        {
            if (cookie.Sequence >= (ushort)cookie.Count
                || _stack.AddTimer(unchecked((uint)cookie.Interval), (_, _) => NextPing(cookie), 0) != 0)
                return 0;

            _stack.CancelTimer(timer);
        }

        Debug.WriteLine("ICMP4: Failed to start timer");
        cookie.Error = PICO_PING_ERR_ABORTED;
        PicoIcmp4Stats stats = new() { Error = cookie.Error };
        cookie.Callback!(&stats);
        Pings.Delete(cookie);
        return -1;
    }

    private void NextPing(Cookie cookie)
    {
        if (Pings.FindKey(cookie) is null || cookie.Error == PICO_PING_ERR_ABORTED
            || cookie.Sequence >= (ushort)cookie.Count)
            return;

        Cookie next;
        try
        {
            next = cookie.Copy();
        }
        catch (OutOfMemoryException)
        {
            return;
        }

        next.Sequence++;
        if (Pings.Insert(next) is not null)
        {
            _setError(_treeError);
            Debug.WriteLine("ICMP4: Failed to insert new cookie in tree");
            return;
        }

        if (SendPing(next) != 0)
            Debug.WriteLine("ICMP4: Failed to send ping");
    }

    private static void ReceivePingReply(PicoFrame* frame)
    {
        var header = (PicoIcmp4Header*)frame->TransportHeader;
        var query = new Cookie()
        {
            Identifier = ReverseWire(header->Header.Identifier),
            Sequence = ReverseWire(header->Header.Sequence),
        };

        if (Pings.FindKey(query) is Cookie cookie)
        {
            if (cookie.Error == PICO_PING_ERR_ABORTED)
                return;

            var ipv4 = (PicoIpv4Header*)frame->NetworkHeader;
            cookie.Error = PICO_PING_ERR_REPLIED;
            PicoIcmp4Stats stats = new()
            {
                Destination = ipv4->Source,
                Sequence = cookie.Sequence,
                Size = cookie.Size,
                Time = unchecked(PicoConstants.Tick - cookie.Timestamp),
                Error = cookie.Error,
                Ttl = ipv4->TimeToLive,
            };
            cookie.Callback?.Invoke(&stats);
        }
        else
        {
            Debug.WriteLine($"Reply for seq={query.Sequence}, not found.");
        }
    }

    internal partial int Ping(byte* destination, int count, int interval, int timeout, int size, PicoIcmp4PingCallback? callback)
    {
        if (destination == null || interval == 0 || timeout == 0 || count == 0)
        {
            _setError(PicoError.Invalid);
            return -1;
        }

        Cookie cookie;
        try
        {
            cookie = new Cookie();
        }
        catch (OutOfMemoryException)
        {
            _setError(PicoError.OutOfMemory);
            return -1;
        }

        uint address;
        if (_ipv4.FromString(destination, &address) < 0)
        {
            _setError(PicoError.Invalid);
            return -1;
        }

        cookie.Destination.Address = address;
        cookie.Sequence = 1;
        cookie.Identifier = _nextIdentifier++;
        cookie.Error = PICO_PING_ERR_PENDING;
        cookie.Size = (ushort)size;
        cookie.Interval = interval;
        cookie.Timeout = timeout;
        cookie.Callback = callback;
        cookie.Count = count;

        if (Pings.Insert(cookie) is not null)
        {
            _setError(_treeError);
            Debug.WriteLine("ICMP4: Failed to insert cookie in tree");
            return -1;
        }

        return SendPing(cookie) == 0 ? cookie.Identifier : -1;
    }

    internal partial int AbortPing(int id)
    {
        int found = 0;
        foreach (PicoTreeNode node in Pings.Traverse())
        {
            var cookie = (Cookie)node.Key!;
            if (cookie.Identifier == (ushort)id)
            {
                cookie.Error = PICO_PING_ERR_ABORTED;
                found++;
            }
        }

        if (found > 0)
            return 0;

        _setError(PicoError.NoEntry);
        return -1;
    }

    private static int DeinitializeCookie(ref object? item)
    {
        item = null;
        return 0;
    }
#endif

    internal partial void Deinitialize()
    {
#if PICO_SUPPORT_PING
        _destroyTree(Pings, DeinitializeCookie);
#endif
        if (ReferenceEquals(_active, this))
            _active = null;
    }

    private static ushort ReverseWire(ushort value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;
}
