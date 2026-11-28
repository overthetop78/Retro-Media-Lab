using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoTcpConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_TCP
internal sealed unsafe partial class PicoTcp(PicoStack stack, Action<PicoError> setError) : IPicoTcpProtocol, IPicoTcpTransport
{
    private const uint MinimumRetransmissionTimeout = 1000;
    private const uint MaximumRetransmissionTimeout = 120000;
    private const byte Lookahead = 0;
    private const byte Recover = 0x03;
    private const byte Blackout = 0x04;
    private const byte WindowFull = 0x06;
    private const byte MaximumRetransmissions = 10;
    private const ulong KeepAliveTimerInterval = 1000;
    private const uint SynTimeout = 2000;
    private const byte MaximumConnectRetries = 3;
    private const ushort InitialCongestionWindow = 2;
    private const int OneGigabyte = 1024 * 1024 * 1024;
    private static readonly PicoQueue TcpInput = new();
    private static readonly PicoQueue TcpOutput = new();
    private PicoProtocol? _protocol;
    public PicoProtocol Protocol => _protocol ??= CreateProtocol();
    private IPicoSocketOperations _sockets = null!;
#if PICO_SUPPORT_IPV4
    private IPicoIpv4Protocol _ipv4 = null!;
    internal void BindIpv4(IPicoIpv4Protocol ipv4) => _ipv4 = ipv4;
#endif
#if PICO_SUPPORT_IPV6
    internal delegate int Ipv6FramePush(PicoFrame* frame, PicoIp6* source, PicoIp6* destination, byte protocol, int hopLimit);
    private Ipv6FramePush _pushIpv6 = null!;
    internal void BindIpv6(Ipv6FramePush push) => _pushIpv6 = push;
#endif
#if PICO_SUPPORT_MUTEX
    private static readonly object Mutex = new();
#endif
    private static PicoError _treeError;

    private struct InputSegment
    {
        internal uint Sequence;
        internal byte* Payload;
        internal ushort PayloadLength;
    }

    private sealed class SegmentQueue(bool input)
    {
        internal readonly bool IsInput = input;
        internal readonly PicoTree Pool = new(input ? CompareInputSegments : CompareSegments,
            error => _treeError = (PicoError)error);
        internal uint MaximumSize;
        internal uint Size;
        internal uint Frames;
    }

    private sealed class SackBlock
    {
        internal uint Left;
        internal uint Right;
        internal SackBlock? Next;
    }

    private sealed class TcpSocket : PicoSocket
    {
        internal readonly SegmentQueue ReceiveQueue = new(input: true);
        internal readonly SegmentQueue SendQueue = new(input: false);
        internal readonly SegmentQueue HoldQueue = new(input: false);

        internal uint SendNext;
        internal uint SendLast;
        internal uint SendOldAcknowledgement;
        internal uint SendRetry;
        internal uint SendLastOutput;

        internal uint AverageRoundTripTime;
        internal uint RoundTripVariance;
        internal uint RetransmissionTimeout;
        internal uint InFlight;
        internal uint RetransmissionTimer;
        internal ulong RetransmissionTimerDue;
        internal ushort CongestionWindowCounter;
        internal ushort CongestionWindow;
        internal ushort SlowStartThreshold;
        internal ushort ReceiveWindow;
        internal ushort ReceiveWindowScale;

        internal uint ReceiveNext;
        internal uint ReceiveAcknowledged;
        internal uint ReceiveProcessed;
        internal ushort Window;
        internal ushort WindowScale;
        internal ushort RemoteClosed;

        internal uint NextTimestamp;
        internal ushort Mss;
        internal byte SackEnabled;
        internal byte TimestampEnabled;
        internal byte MssEnabled;
        internal byte ScaleEnabled;
        internal SackBlock? Sacks;
        internal byte Jumbo;
        internal uint LingerTimeout;

        internal byte TransmissionMode;
        internal byte DuplicateAcknowledgements;
        internal byte Backoff;
        internal byte LocalZeroWindow;

        internal uint KeepAliveTimer;
        internal ulong AcknowledgementTimestamp;
        internal uint KeepAliveTime;
        internal uint KeepAliveInterval;
        internal uint KeepAliveProbes;
        internal uint KeepAliveRetries;

        internal uint FinTimer;
    }

    private static void SetRetransmissionTimeout(TcpSocket socket, uint timeout)
    {
        if (timeout < MinimumRetransmissionTimeout)
            timeout = MinimumRetransmissionTimeout;
        if (timeout > MaximumRetransmissionTimeout)
            timeout = MaximumRetransmissionTimeout;
        socket.RetransmissionTimeout = timeout;
    }

    private static void InitializeSocketQueues(TcpSocket socket, uint mss)
    {
        socket.Mss = unchecked((ushort)(mss - HeaderSize));
        socket.ReceiveQueue.MaximumSize = PicoSocketConstants.DefaultQueue;
        socket.SendQueue.MaximumSize = PicoSocketConstants.DefaultQueue;
        socket.HoldQueue.MaximumSize = 2u * socket.Mss;
        SetRetransmissionTimeout(socket, MinimumRetransmissionTimeout);
        socket.EnableOption(PicoSocketConstants.OptionTcpNoDelay);
        socket.LingerTimeout = PicoSocketConstants.LingerTimeout;
    }

    internal void BindSockets(IPicoSocketOperations sockets) => _sockets = sockets;

    private PicoProtocol CreateProtocol()
    {
        var protocol = new PicoProtocol
        {
            Number = PicoAddressing.ProtocolTcp,
            Layer = PicoProtocolLayer.Transport,
            ProcessInput = (self, frame) => _sockets.ProcessTransportInput(self, frame),
            ProcessOutput = ProcessOutput,
            Push = Push,
            Input = TcpInput,
            Output = TcpOutput,
        };
        "tcp"u8.CopyTo(protocol.Name);
        return protocol;
    }

    private ushort GetSocketMss(PicoSocket socket)
    {
        var tcp = (TcpSocket)socket;
        if (tcp.Mss > 0)
            return unchecked((ushort)(tcp.Mss + HeaderSize));
        return unchecked((ushort)_sockets.GetMss(socket));
    }

    private int CheckListenClose(PicoSocket socket)
    {
        if (socket.TcpState == PicoSocketConstants.StateTcpListen)
        {
            _sockets.Delete(socket);
            return 0;
        }
        return -1;
    }

    private static void DeinitializeProtocol()
    {
        TcpInput.Empty();
        TcpOutput.Empty();
    }

    PicoSocket? IPicoTcpProtocol.Open(ushort family) => Open(family);
    uint IPicoTcpProtocol.Read(PicoSocket socket, void* buffer, uint length) => Read(socket, buffer, length);
    int IPicoTcpProtocol.InitializeConnection(PicoSocket socket) => InitializeConnection(socket);
    int IPicoTcpProtocol.Input(PicoSocket socket, PicoFrame* frame) => Input(socket, frame);
    ushort IPicoTcpProtocol.Checksum(PicoFrame* frame) => Checksum(frame);
    ushort IPicoTcpProtocol.ChecksumIpv4(PicoFrame* frame) => ChecksumIpv4(frame);
#if PICO_SUPPORT_IPV6
    ushort IPicoTcpProtocol.ChecksumIpv6(PicoFrame* frame) => ChecksumIpv6(frame);
#endif
    ushort IPicoTcpProtocol.Overhead(PicoSocket socket) => Overhead(socket);
    int IPicoTcpProtocol.Output(PicoSocket socket, int loopScore) => Output(socket, loopScore);
    int IPicoTcpProtocol.IsReceiveQueueEmpty(PicoSocket socket) => IsReceiveQueueEmpty(socket);
    int IPicoTcpProtocol.ReplyReset(PicoFrame* frame) => ReplyReset(frame);
    void IPicoTcpProtocol.CleanupQueues(PicoSocket socket) => CleanupQueues(socket);
    void IPicoTcpProtocol.NotifyClosing(PicoSocket socket) => NotifyClosing(socket);
    void IPicoTcpProtocol.UpdateFlags(PicoFrame* frame, PicoSocket socket) => UpdateFlags(frame, socket);
    int IPicoTcpProtocol.SetReceiveBufferSize(PicoSocket socket, uint value) => SetReceiveBufferSize(socket, value);
    int IPicoTcpProtocol.SetSendBufferSize(PicoSocket socket, uint value) => SetSendBufferSize(socket, value);
    int IPicoTcpProtocol.GetReceiveBufferSize(PicoSocket socket, uint* value) => GetReceiveBufferSize(socket, value);
    int IPicoTcpProtocol.GetSendBufferSpace(PicoSocket socket, uint* value) => GetSendBufferSpace(socket, value);
    int IPicoTcpProtocol.GetSendBufferSize(PicoSocket socket, uint* value) => GetSendBufferSize(socket, value);
    int IPicoTcpProtocol.SetKeepAliveProbes(PicoSocket socket, uint value) => SetKeepAliveProbes(socket, value);
    int IPicoTcpProtocol.SetKeepAliveInterval(PicoSocket socket, uint value) => SetKeepAliveInterval(socket, value);
    int IPicoTcpProtocol.SetKeepAliveTime(PicoSocket socket, uint value) => SetKeepAliveTime(socket, value);
    int IPicoTcpProtocol.SetLinger(PicoSocket socket, uint value) => SetLinger(socket, value);
    ushort IPicoTcpProtocol.GetSocketMss(PicoSocket socket) => GetSocketMss(socket);
    int IPicoTcpProtocol.CheckListenClose(PicoSocket socket) => CheckListenClose(socket);
    void IPicoTcpProtocol.Deinitialize() => DeinitializeProtocol();

    PicoSocket? IPicoTcpTransport.Open(ushort family) => Open(family);
    int IPicoTcpTransport.GetReceiveBufferSize(PicoSocket socket, uint* value) => GetReceiveBufferSize(socket, value);
    int IPicoTcpTransport.GetSendBufferSize(PicoSocket socket, uint* value) => GetSendBufferSize(socket, value);
    void IPicoTcpTransport.SetReceiveBufferSize(PicoSocket socket, uint size) => SetReceiveBufferSize(socket, size);
    void IPicoTcpTransport.SetSendBufferSize(PicoSocket socket, uint size) => SetSendBufferSize(socket, size);
    void IPicoTcpTransport.SetKeepAliveProbes(PicoSocket socket, uint count) => SetKeepAliveProbes(socket, count);
    void IPicoTcpTransport.SetKeepAliveTime(PicoSocket socket, uint time) => SetKeepAliveTime(socket, time);
    void IPicoTcpTransport.SetKeepAliveInterval(PicoSocket socket, uint interval) => SetKeepAliveInterval(socket, interval);
    void IPicoTcpTransport.SetLinger(PicoSocket socket, uint value) => SetLinger(socket, value);
    void IPicoTcpTransport.CleanupQueues(PicoSocket socket) => CleanupQueues(socket);
    void IPicoTcpTransport.Input(PicoSocket socket, PicoFrame* frame) => Input(socket, frame);
    bool IPicoTcpTransport.IsReceiveQueueEmpty(PicoSocket socket) => IsReceiveQueueEmpty(socket) != 0;
    int IPicoTcpTransport.Read(PicoSocket socket, void* buffer, uint length) => unchecked((int)Read(socket, buffer, length));
    void IPicoTcpTransport.UpdateFlags(PicoFrame* frame, PicoSocket socket) => UpdateFlags(frame, socket);

    internal PicoSocket? Open(ushort family)
    {
        TcpSocket socket;
        try
        {
            socket = new TcpSocket();
        }
        catch (OutOfMemoryException)
        {
            return null;
        }
        socket.Timestamp = stack.TimeMilliseconds();
        _sockets.SetFamily(socket, family);
        InitializeSocketQueues(socket, _sockets.GetMss(socket));

#if PICO_TCP_SUPPORT_SOCKET_STATS
        if (StartSocketStatistics(socket) == 0)
        {
            Log("TCP: Failed to start socket statistics timer");
            return null;
        }
#endif
        socket.KeepAliveTimer = StartKeepAliveTimer(socket);
        if (socket.KeepAliveTimer == 0)
        {
            Log("TCP: Failed to start keepalive timer");
            return null;
        }
        SetReceiveSpace(socket);
        return socket;
    }

#if PICO_TCP_SUPPORT_SOCKET_STATS
    private uint StartSocketStatistics(TcpSocket socket) =>
        stack.AddTimer(2000, (now, _) => SocketStatistics(socket, now), 0);

    private void SocketStatistics(TcpSocket socket, ulong now)
    {
        Log($"STATISTIC> [{unchecked((uint)now)}] socket state: {socket.State:x2} --> local port:{NetworkOrder(socket.LocalPort)} remote port: {NetworkOrder(socket.RemotePort)} queue size: {socket.SendQueue.Size} snd_una: {Sequence((PicoFrame*)FirstSegment(socket.SendQueue)):x8} snd_nxt: {socket.SendNext:x8} cwnd: {socket.CongestionWindow}");
        if (StartSocketStatistics(socket) == 0)
            Log("TCP: Failed to start socket statistics timer");
    }
#endif

    private uint StartKeepAliveTimer(TcpSocket socket) =>
        stack.AddTimer(KeepAliveTimerInterval, (now, _) => KeepAlive(socket, now), 0);

    private void RetryConnection(TcpSocket socket)
    {
        if (socket.TcpState == PicoSocketConstants.StateTcpEstablished)
        {
            Log("TCP> Connection is already established: no retry needed. good.");
            return;
        }

        if (socket.Backoff > MaximumConnectRetries)
        {
            Log("TCP> Connection timeout.");
            if (socket.Wakeup is { } wakeup)
            {
                setError(PicoError.ConnectionRefused);
                wakeup(PicoSocketConstants.EventError, socket);
            }

            _sockets.Delete(socket);
            return;
        }

        Log($"TCP> SYN retry {socket.Backoff}...");
        socket.Backoff++;
        InitializeConnection(socket);
    }

    internal int InitializeConnection(PicoSocket socket)
    {
        var tcp = (TcpSocket)socket;
        ushort optionSize = OptionsSize(tcp, Syn);
        PicoFrame* frame = _sockets.AllocateFrame(tcp, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return -1;

        bool queued = false;
        try
        {
            frame->PayloadLength = 0;
            frame->Payload = frame->Buffer;
            var header = (PicoTcpHeader*)frame->TransportHeader;
            if (tcp.SendNext == 0)
                tcp.SendNext = stack.Random();
            tcp.SendLast = tcp.SendNext;
            tcp.CongestionWindow = InitialCongestionWindow;
            ushort mtu = unchecked((ushort)_sockets.GetMss(socket));
            tcp.Mss = unchecked((ushort)(mtu - HeaderSize));
            ushort segments = unchecked((ushort)(PicoSocketConstants.DefaultQueue / tcp.Mss));
            tcp.SlowStartThreshold = unchecked((ushort)(segments - (segments >> 3)));
            header->Sequence = NetworkOrder(tcp.SendNext);
            header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | tcp.Jumbo));
            header->Flags = Syn;
            SetReceiveSpace(tcp);
            header->ReceiveWindow = NetworkOrder(tcp.Window);
            AddOptions(tcp, frame, Syn, optionSize, stack.TimeMilliseconds());
            header->Transport.SourcePort = tcp.LocalPort;
            header->Transport.DestinationPort = tcp.RemotePort;
            frame->LocalIp = socket.LocalAddress.Ipv4;
            header->Checksum = 0;
            header->Checksum = NetworkOrder(Checksum(frame));
            Log($"Sending SYN... (ports: {NetworkOrder(tcp.LocalPort)} - {NetworkOrder(tcp.RemotePort)}) size: {frame->BufferLength}");
            tcp.RetransmissionTimer = stack.AddTimer(SynTimeout << tcp.Backoff, (_, _) => RetryConnection(tcp), 0);
            if (tcp.RetransmissionTimer == 0)
            {
                Log("TCP: Failed to start initconn_retry timer");
                return -1;
            }
            queued = TcpOutput.Enqueue(frame) > 0;
            return 0;
        }
        finally
        {
            if (!queued)
                PicoFrameOperations.Discard(frame);
        }
    }

    private int ProcessOutput(PicoProtocol protocol, PicoFrame* frame)
    {
        var socket = (TcpSocket)PicoSocketOperations.ResolveSocket(frame->Socket);
        var header = (PicoTcpHeader*)frame->TransportHeader;
        socket.Timestamp = stack.TimeMilliseconds();
        if (frame->PayloadLength > 0)
            Log($"Process out: sending {(nuint)frame:x} ({frame->PayloadLength} bytes)");
        else
            Log("Sending empty packet");

        if (frame->PayloadLength > 0)
        {
            uint end = unchecked(Sequence(frame) + frame->PayloadLength);
            if (PicoStack.CompareSequence(end, socket.SendNext) > 0)
            {
                socket.SendNext = end;
                Log($"pico_tcp_process_out: snd_nxt is now {socket.SendNext:x8}");
            }
        }
        else if (header->Flags != Ack)
        {
            Log($"pico_tcp_process_out: non-pure ACK with len=0, fl:{header->Flags:x4}");
        }

        stack.SendNetwork(frame);
        return 0;
    }

    private static void AddSendFlags(TcpSocket socket, PicoFrame* frame)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (socket.ReceiveNext != 0 &&
            (socket.ReceiveAcknowledged == 0 ||
             PicoStack.CompareSequence(socket.ReceiveAcknowledged, socket.ReceiveNext) != 0 ||
             (header->Flags & Ack) != 0))
        {
            header->Flags |= Ack;
            header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
            socket.ReceiveAcknowledged = socket.ReceiveNext;
        }
        if ((header->Flags & Syn) != 0)
            socket.SendNext++;
        if (frame->PayloadLength > 0)
        {
            header->Flags |= PshAck;
            header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
            socket.ReceiveAcknowledged = socket.ReceiveNext;
        }
    }

    private int EnqueueSendCopy(TcpSocket socket, PicoFrame* frame)
    {
        PicoFrame* copy = PicoFrameOperations.Copy(frame);
        if (copy == null)
        {
            setError(PicoError.OutOfMemory);
            return -1;
        }
        if (TcpOutput.Enqueue(copy) > 0)
        {
            if (frame->PayloadLength > 0)
            {
                socket.InFlight++;
                socket.SendNext = unchecked(socket.SendNext + frame->PayloadLength);
            }
        }
        else
        {
            PicoFrameOperations.Discard(copy);
        }
        return 0;
    }

    private int SendSegment(TcpSocket socket, PicoFrame* frame)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        if (header->Sequence == 0)
            header->Sequence = NetworkOrder(socket.SendNext);
        AddSendFlags(socket, frame);
        frame->Start = frame->TransportHeader + HeaderSize;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
        frame->LocalIp = socket.LocalAddress.Ipv4;
        return EnqueueSendCopy(socket, frame);
    }

    private int SendSynAck(TcpSocket socket)
    {
        ushort optionSize = OptionsSize(socket, SynAck);
        PicoFrame* frame = _sockets.AllocateFrame(socket, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return -1;
        try
        {
            var header = (PicoTcpHeader*)frame->TransportHeader;
            header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | socket.Jumbo));
            header->Flags = SynAck;
            header->ReceiveWindow = NetworkOrder(socket.Window);
            header->Sequence = NetworkOrder(socket.SendNext);
            socket.ReceiveProcessed = NetworkOrder(header->Sequence);
            socket.SendLast = socket.SendNext;
            SetReceiveSpace(socket);
            AddOptions(socket, frame, header->Flags, optionSize, stack.TimeMilliseconds());
            frame->PayloadLength = 0;
            frame->Timestamp = stack.TimeMilliseconds();
            SendSegment(socket, frame);
            return 0;
        }
        finally
        {
            PicoFrameOperations.Discard(frame);
        }
    }

    private int SendResetSegment(TcpSocket socket, uint wireSequence)
    {
        ushort optionSize = OptionsSize(socket, Rst);
        PicoFrame* frame = _sockets.AllocateFrame(socket, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return -1;

        frame->PayloadLength = 0;
        frame->Payload = frame->Buffer;
        Log("TCP SEND_RST >>>>>>>>>>>>>>> START");
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | socket.Jumbo));
        header->Flags = Rst;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        SetReceiveSpace(socket);
        AddOptions(socket, frame, Rst, optionSize, stack.TimeMilliseconds());
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        header->Sequence = wireSequence;
        header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
        socket.ReceiveAcknowledged = socket.ReceiveNext;
        frame->Start = frame->TransportHeader + HeaderSize;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
        frame->LocalIp = socket.LocalAddress.Ipv4;
        if (TcpOutput.Enqueue(frame) <= 0)
            PicoFrameOperations.Discard(frame);
        Log("TCP SEND_RST >>>>>>>>>>>>>>> DONE");
        return 0;
    }

    private int SendReset(TcpSocket socket, PicoFrame* received)
    {
        if (received != null && socket.TcpState > PicoSocketConstants.StateTcpSynReceived)
        {
            var header = (PicoTcpHeader*)received->TransportHeader;
            return SendResetSegment(socket, header->Acknowledgement);
        }

        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpClosed;
        int result = SendResetSegment(socket, NetworkOrder(socket.SendNext));
        socket.State &= 0xff00;
        socket.State |= PicoSocketConstants.StateClosed;
        socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
        _sockets.Delete(socket);
        return result;
    }

    private static void FillResetPayload(PicoFrame* received, PicoFrame* frame)
    {
        if (PicoProtocol.IsIpv4(received))
        {
            var source = (PicoIpv4Header*)received->NetworkHeader;
            var destination = (PicoIpv4Header*)frame->NetworkHeader;
            *destination = *source;
            destination->Destination = source->Source;
            destination->Source = source->Destination;
            Log("Making IPv4 reset frame...");
        }
        else
        {
            Buffer.MemoryCopy(received->NetworkHeader, frame->NetworkHeader, 40, 40);
            Unsafe.WriteUnaligned(frame->NetworkHeader + 24, Unsafe.ReadUnaligned<PicoIp6>(received->NetworkHeader + 8));
            Unsafe.WriteUnaligned(frame->NetworkHeader + 8, Unsafe.ReadUnaligned<PicoIp6>(received->NetworkHeader + 24));
        }

        var original = (PicoTcpHeader*)received->TransportHeader;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Transport.DestinationPort = original->Transport.SourcePort;
        header->Transport.SourcePort = original->Transport.DestinationPort;
    }

    private static void FillResetHeader(PicoFrame* received, PicoTcpHeader* original, PicoFrame* frame, PicoTcpHeader* header)
    {
        if ((original->Flags & Ack) == 0)
            header->Flags |= Ack;

        header->ReceiveWindow = 0;
        var receivedHeader = (PicoTcpHeader*)received->TransportHeader;
        header->Sequence = (receivedHeader->Flags & Ack) != 0 ? receivedHeader->Acknowledgement : 0u;
        header->Acknowledgement = 0;
        if ((original->Flags & Ack) == 0)
            header->Acknowledgement = NetworkOrder(unchecked(NetworkOrder(receivedHeader->Sequence) + received->PayloadLength));
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
    }

    internal int ReplyReset(PicoFrame* received)
    {
        var original = (PicoTcpHeader*)received->TransportHeader;
        if ((original->Flags & Rst) != 0)
            return -1;

        Log("TCP> sending RST ...");
        var socket = PicoSocketOperations.ResolveSocket(received->Socket);
        PicoProtocol network = socket.Network!;
        PicoFrame* frame = network.Allocate(network, null, HeaderSize);
        if (frame == null)
        {
            setError(PicoError.OutOfMemory);
            return -1;
        }

        FillResetPayload(received, frame);
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Length = unchecked((byte)(HeaderSize << 2));
        header->Flags = Rst;
        FillResetHeader(received, original, frame, header);

#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame))
        {
            frame->LocalIp = socket.LocalAddress.Ipv4;
            Log("Pushing IPv4 reset frame...");
            _ipv4.PushFrame(frame, &((PicoIpv4Header*)frame->NetworkHeader)->Destination, PicoAddressing.ProtocolTcp);
            return 0;
        }
#endif
#if PICO_SUPPORT_IPV6
        _pushIpv6(frame, null, (PicoIp6*)(frame->NetworkHeader + 24), PicoAddressing.ProtocolTcp, 0);
#else
        PicoFrameOperations.Discard(frame);
#endif
        return 0;
    }

    private int SendUnsynchronizedReset(PicoSocket socket, PicoFrame* received)
    {
        var tcp = (TcpSocket)socket;
        ushort optionSize = OptionsSize(tcp, RstAck);
        var original = (PicoTcpHeader*)received->TransportHeader;
        Log($"TCP SEND RST (NON-SYNC) >>>>>>>>>>>>>>>>>> state {socket.TcpState:x}");
        if (socket.TcpState == PicoSocketConstants.StateTcpListen)
        {
            if ((received->Flags & Rst) != 0)
                return 0;

            return ReplyReset(received);
        }

        PicoFrame* frame = _sockets.AllocateFrame(socket, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return -1;

        frame->PayloadLength = 0;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | tcp.Jumbo));
        header->Flags = RstAck;
        header->ReceiveWindow = NetworkOrder(tcp.Window);
        SetReceiveSpace(tcp);
        AddOptions(tcp, frame, RstAck, optionSize, stack.TimeMilliseconds());
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        header->Sequence = (original->Flags & Ack) != 0 ? original->Acknowledgement : 0u;
        header->Acknowledgement = NetworkOrder(unchecked(Sequence(received) + received->PayloadLength));
        tcp.ReceiveAcknowledged = tcp.ReceiveNext;
        frame->Start = frame->TransportHeader + HeaderSize;
        header->ReceiveWindow = NetworkOrder(tcp.Window);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
        frame->LocalIp = socket.LocalAddress.Ipv4;
        TcpOutput.Enqueue(frame);

        Log("TCP SEND_RST (NON_SYNC) >>>>>>>>>>>>>>> DONE, ...");
        return 0;
    }

    private int ReceiveSynAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (Acknowledgement(frame) == unchecked(1u + tcp.SendNext))
        {
            stack.CancelTimer(tcp.RetransmissionTimer);
            tcp.RetransmissionTimer = 0;

            tcp.ReceiveNext = NetworkOrder(header->Sequence);
            tcp.ReceiveProcessed = unchecked(tcp.ReceiveNext + 1u);
            ProcessAcknowledgement(socket, frame);
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpEstablished;
            Log($"TCP> Established. State: {socket.State:x}");
            socket.Wakeup?.Invoke(PicoSocketConstants.EventConnection, socket);
            socket.PendingEvents |= PicoSocketConstants.EventWrite;
            tcp.ReceiveNext++;
            tcp.SendNext++;
            SendAcknowledgement(tcp);
            return 0;
        }
        else if ((header->Flags & Rst) == 0)
        {
            Log("TCP> Not established, RST sent.");
            SendUnsynchronizedReset(socket, frame);
            return 0;
        }
        else
        {
            return 0;
        }
    }

    private static void SetInitialReceivePoint(PicoSocket socket)
    {
        var tcp = (TcpSocket)socket;
        tcp.ReceiveProcessed = tcp.ReceiveNext;
    }

    private int ReceiveFirstAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        Log($"ACK in SYN_RECV: expecting {tcp.SendNext:x8} got {Acknowledgement(frame):x8}");
        if (tcp.SendNext == Acknowledgement(frame))
        {
            SetInitialReceivePoint(socket);
            ProcessAcknowledgement(socket, frame);
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpEstablished;
            Log($"TCP: Established. State now: {socket.State:x4}");
            if (socket.Parent is null && socket.Wakeup is { } wakeup)
            {
                Log("FIRST ACK - No parent found -> sending socket");
                wakeup(PicoSocketConstants.EventConnection, socket);
            }
            if (socket.Parent is { Wakeup: { } parentWakeup } parent)
            {
                Log("FIRST ACK - Parent found -> listening socket");
                socket.Wakeup = parentWakeup;
                parentWakeup(PicoSocketConstants.EventConnection, parent);
            }

            socket.PendingEvents |= PicoSocketConstants.EventWrite;
            Log($"tcp_first_ack: snd_nxt is now {tcp.SendNext:x8}");
            return 0;
        }
        else if ((header->Flags & Rst) == 0)
        {
            SendUnsynchronizedReset(socket, frame);
            return 0;
        }
        else
        {
            return 0;
        }
    }

    private int ReceiveSyn(TcpSocket listener, PicoFrame* frame)
    {
        if (listener.PendingConnections >= listener.MaxBacklog)
            return -1;
        var child = (TcpSocket?)_sockets.Clone(listener);
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (child is null)
            return -1;

        bool registered = false;
        void* originalSocket = frame->Socket;
        try
        {
            if (listener.LocalPort == 0)
                child.LocalPort = header->Transport.DestinationPort;
#if PICO_TCP_SUPPORT_SOCKET_STATS
            if (StartSocketStatistics(listener) == 0)
            {
                Log("TCP: Failed to start socket statistics timer");
                return -1;
            }
#endif
            child.RemotePort = header->Transport.SourcePort;
#if PICO_SUPPORT_IPV4
            if (PicoProtocol.IsIpv4(frame))
            {
                var ip = (PicoIpv4Header*)frame->NetworkHeader;
                child.RemoteAddress.Ipv4 = ip->Source;
                child.LocalAddress.Ipv4 = ip->Destination;
            }
#endif
#if PICO_SUPPORT_IPV6
            if (PicoProtocol.IsIpv6(frame))
            {
                child.RemoteAddress.Ipv6 = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + 8);
                child.LocalAddress.Ipv6 = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + 24);
            }
#endif
            frame->Socket = PicoSocketOperations.GetSocketIdentity(child);
            ushort mtu = unchecked((ushort)_sockets.GetMss(child));
            child.Mss = unchecked((ushort)(mtu - HeaderSize));
            if (ParseOptions(frame) < 0)
                return -1;
            child.ReceiveQueue.MaximumSize = PicoSocketConstants.DefaultQueue;
            child.SendQueue.MaximumSize = PicoSocketConstants.DefaultQueue;
            child.HoldQueue.MaximumSize = 2u * mtu;
            child.ReceiveNext = unchecked(NetworkOrder(header->Sequence) + 1);
            child.SendNext = stack.Random();
            child.SendLast = child.SendNext;
            child.CongestionWindow = InitialCongestionWindow;
            ushort segments = unchecked((ushort)(PicoSocketConstants.DefaultQueue / child.Mss));
            child.SlowStartThreshold = unchecked((ushort)(segments - (segments >> 3)));
            child.ReceiveWindow = NetworkOrder(header->ReceiveWindow);
            child.Jumbo = (byte)(header->Length & 0x07);
            child.LingerTimeout = PicoSocketConstants.LingerTimeout;
            listener.PendingConnections++;
            child.Parent = listener;
            child.Wakeup = listener.Wakeup;
            SetRetransmissionTimeout(child, MinimumRetransmissionTimeout);
            child.State = PicoSocketConstants.StateBound | PicoSocketConstants.StateConnected | PicoSocketConstants.StateTcpSynReceived;
            if (_sockets.Add(child) < 0)
            {
                listener.PendingConnections--;
                return -1;
            }
            registered = true;
            SendSynAck(child);
            Log($"SYNACK sent, socket added. snd_nxt is {child.SendNext:x8}");
            return 0;
        }
        finally
        {
            if (!registered)
            {
                frame->Socket = originalSocket;
                try { CleanupQueues(child); }
                finally
                {
                    if (child.Handle.IsAllocated)
                        child.Handle.Free();
                }
            }
        }
    }

    private int ReceiveRepeatedSyn(TcpSocket socket, PicoFrame* frame)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (socket.ReceiveNext == unchecked(NetworkOrder(header->Sequence) + 1))
        {
            socket.SendNext = unchecked(socket.SendNext - 1);
            SendSynAck(socket);
            return 0;
        }

        SendReset(socket, frame);
        return -1;
    }

    private void KeepAlive(TcpSocket socket, ulong now)
    {
        if (socket.TcpState == PicoSocketConstants.StateTcpEstablished && socket.KeepAliveTime > 0)
        {
            ulong elapsed = unchecked(now - socket.AcknowledgementTimestamp);
            if (socket.KeepAliveTime < elapsed)
            {
                if (socket.KeepAliveRetries == 0)
                {
                    SendProbe(socket);
                    socket.KeepAliveRetries++;
                }
                if (socket.KeepAliveRetries > socket.KeepAliveProbes && socket.Wakeup is { } wakeup)
                {
                    setError(PicoError.ConnectionReset);
                    wakeup(PicoSocketConstants.EventError, socket);
                }
                if (unchecked(socket.KeepAliveRetries * (ulong)socket.KeepAliveInterval + socket.KeepAliveTime) < elapsed)
                {
                    SendProbe(socket);
                    socket.KeepAliveRetries++;
                }
            }
            else
            {
                socket.KeepAliveRetries = 0;
            }
        }
        socket.KeepAliveTimer = StartKeepAliveTimer(socket);
        if (socket.KeepAliveTimer == 0)
        {
            Log("TCP: Failed to start keepalive timer");
            socket.Wakeup?.Invoke(PicoSocketConstants.EventError, socket);
        }
    }

    private void CheckWindowUpdate(TcpSocket socket, int space, uint shift)
    {
        if ((uint)space != socket.Window || shift != socket.WindowScale || space - socket.Window > (int)((uint)space >> 2))
        {
            socket.Window = unchecked((ushort)space);
            socket.WindowScale = unchecked((ushort)shift);
            if (socket.Window == 0)
                socket.LocalZeroWindow = 1;
            else if (socket.LocalZeroWindow != 0)
            {
                socket.LocalZeroWindow = 0;
                SendAcknowledgement(socket);
            }
        }
    }

    private void SetReceiveSpace(TcpSocket socket)
    {
        int space = socket.ReceiveQueue.MaximumSize == 0
            ? OneGigabyte
            : unchecked((int)(socket.ReceiveQueue.MaximumSize - socket.ReceiveQueue.Size));
        uint shift = 0;
        if (space < 0)
            space = 0;
#if PICO_USE_WSCALE
        while (space > ushort.MaxValue)
        {
            space = (int)((uint)space >> 1);
            shift++;
        }
#else
        if (space > ushort.MaxValue)
            space = ushort.MaxValue;
#endif
        CheckWindowUpdate(socket, space, shift);
    }

    private void SendEmpty(TcpSocket socket, ushort flags, bool keepAlive)
    {
        ushort optionSize = OptionsSize(socket, flags);
        PicoFrame* frame = _sockets.AllocateFrame(socket, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return;

        frame->PayloadLength = 0;
        frame->Payload = frame->Buffer;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | socket.Jumbo));
        header->Flags = unchecked((byte)flags);
        header->ReceiveWindow = NetworkOrder(socket.Window);
        SetReceiveSpace(socket);
        AddOptions(socket, frame, flags, optionSize, stack.TimeMilliseconds());
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        header->Sequence = NetworkOrder(socket.SendNext);
        if ((flags & Ack) != 0)
            header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
        if (keepAlive)
            header->Sequence = NetworkOrder(unchecked(socket.SendNext - 1));
        socket.ReceiveAcknowledged = socket.ReceiveNext;
        frame->Start = frame->TransportHeader + HeaderSize;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
        frame->LocalIp = socket.LocalAddress.Ipv4;
        TcpOutput.Enqueue(frame);
    }

    private void SendAcknowledgement(TcpSocket socket) => SendEmpty(socket, Ack, keepAlive: false);

    private void SendProbe(TcpSocket socket) => SendEmpty(socket, PshAck, keepAlive: true);

    private void DeleteAfterLinger(TcpSocket socket)
    {
        if (socket.TcpState is not (PicoSocketConstants.StateTcpTimeWait or PicoSocketConstants.StateTcpClosing))
        {
            Log($"Called deltcb in state = {socket.State:x4} (sending reset!)");
            SendResetSegment(socket, NetworkOrder(socket.SendNext));
        }
        else
        {
            Log($"Called deltcb in state = {socket.State:x4}");
        }

        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpClosed;
        socket.State &= 0xff00;
        socket.State |= PicoSocketConstants.StateClosed;
        socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
        _sockets.Delete(socket);
    }

    private void Linger(TcpSocket socket)
    {
        stack.CancelTimer(socket.FinTimer);
        socket.FinTimer = stack.AddTimer(socket.LingerTimeout, (_, _) => DeleteAfterLinger(socket), 0);
        if (socket.FinTimer == 0)
        {
            Log("TCP: failed to start delete callback timer, deleting socket now");
            DeleteAfterLinger(socket);
        }
    }

    private void SendFin(TcpSocket socket)
    {
        ushort optionSize = OptionsSize(socket, Fin);
        PicoFrame* frame = _sockets.AllocateFrame(socket, null, unchecked((ushort)(HeaderSize + optionSize)));
        if (frame == null)
            return;

        frame->PayloadLength = 0;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        header->Length = unchecked((byte)(((HeaderSize + optionSize) << 2) | socket.Jumbo));
        header->Flags = Fin | Ack;
        header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
        socket.ReceiveAcknowledged = socket.ReceiveNext;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        SetReceiveSpace(socket);
        AddOptions(socket, frame, Fin, optionSize, stack.TimeMilliseconds());
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        header->Sequence = NetworkOrder(socket.SendNext);

        frame->Start = frame->TransportHeader + HeaderSize;
        header->ReceiveWindow = NetworkOrder(socket.Window);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
        if (socket.LingerTimeout > 0)
        {
            frame->LocalIp = socket.LocalAddress.Ipv4;
            TcpOutput.Enqueue(frame);
            socket.SendNext++;
        }
        else
        {
            PicoFrameOperations.Discard(frame);
        }

        Linger(socket);
    }

    private bool CheckLocalClosing(TcpSocket socket)
    {
        if (socket.TcpState != PicoSocketConstants.StateTcpEstablished)
            return false;

        Log("TCP> buffer empty, shutdown established ...");
        SendFin(socket);
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpFinWait1;
        return true;
    }

    private bool CheckRemoteClosing(TcpSocket socket)
    {
        if (socket.TcpState != PicoSocketConstants.StateTcpCloseWait)
            return false;

        SendFin(socket);
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpLastAck;
        Log("TCP> STATE: LAST_ACK.");
        return true;
    }

    internal void NotifyClosing(PicoSocket socket)
    {
        var tcp = (TcpSocket)socket;
        if (tcp.SendQueue.Frames == 0 && !CheckLocalClosing(tcp))
            CheckRemoteClosing(tcp);
    }

    private int ReceiveFinWaitAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log("RECEIVED ACK IN FIN_WAIT1");
        ProcessAcknowledgement(socket, frame);
        Log($"FIN_WAIT1: ack is {Acknowledgement(frame):x8} - snd_nxt is {tcp.SendNext:x8}");
        if (Acknowledgement(frame) == unchecked(tcp.SendNext - 1u))
        {
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpFinWait2;
            Log("TCP> IN STATE FIN_WAIT2");
        }
        return 0;
    }

    private int ReceiveFinWaitFin(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log("TCP> received fin in FIN_WAIT2");
        tcp.ReceiveNext = unchecked(Sequence(frame) + 1u);
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpTimeWait;
        socket.State |= PicoSocketConstants.StateShutRemote;
        socket.Wakeup?.Invoke(PicoSocketConstants.EventClose, socket);

        if (frame->PayloadLength > 0)
            ReceiveData(socket, frame);

        SendAcknowledgement(tcp);
        Linger(tcp);
        return 0;
    }

    private int ReceiveClosingAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log("TCP> received ack in CLOSING");
        ProcessAcknowledgement(socket, frame);
        Log($"CLOSING: ack is {Acknowledgement(frame):x8} - snd_nxt is {tcp.SendNext:x8}");
        if (Acknowledgement(frame) == tcp.SendNext)
        {
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpTimeWait;
            Linger(tcp);
        }
        return 0;
    }

    private int ReceiveLastAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log($"LAST_ACK: ack is {Acknowledgement(frame):x8} - snd_nxt is {tcp.SendNext:x8}");
        if (Acknowledgement(frame) == tcp.SendNext)
        {
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpClosed;
            socket.State &= 0xff00;
            socket.State |= PicoSocketConstants.StateClosed;
            socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
            _sockets.Delete(socket);
        }
        return 0;
    }

    private static void AttemptCloseWait(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        if (PicoStack.CompareSequence(Sequence(frame), tcp.ReceiveNext) == 0)
        {
            tcp.ReceiveNext = unchecked(Sequence(frame) + 1u);
            if (PicoStack.CompareSequence(Sequence(frame), tcp.ReceiveProcessed) == 0)
            {
                if (socket.TcpState == PicoSocketConstants.StateTcpEstablished)
                {
                    Log("Changing state to CLOSE_WAIT");
                    socket.State &= 0x00ff;
                    socket.State |= PicoSocketConstants.StateTcpCloseWait;
                }

                socket.State |= PicoSocketConstants.StateShutRemote;
                Log("TCP> Close-wait");
                socket.Wakeup?.Invoke(PicoSocketConstants.EventClose, socket);
            }
            else
            {
                tcp.RemoteClosed = 1;
            }
        }
    }

    private int ReceiveCloseWait(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (frame->PayloadLength > 0)
            ReceiveData(socket, frame);
        if ((header->Flags & Ack) != 0)
            ProcessAcknowledgement(socket, frame);

        Log($"called close_wait, in state {socket.State:x8}, f->flags: 0x{frame->Flags:x2}, hdr->flags: 0x{header->Flags:x2}");
        AttemptCloseWait(socket, frame);

        if (socket.TcpState is PicoSocketConstants.StateTcpCloseWait or PicoSocketConstants.StateTcpEstablished)
        {
            Log($"In closewait: Sending ack! (state is {socket.State:x8})");
            SendAcknowledgement(tcp);
        }

        return 0;
    }

    private int ReceiveFin(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log("TCP> Received FIN in FIN_WAIT1");
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpClosing;
        tcp.ReceiveProcessed = unchecked(tcp.ReceiveNext + 1u);
        tcp.ReceiveNext++;
        SendAcknowledgement(tcp);
        return 0;
    }

    private int ReceiveFinAcknowledgement(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        Log("TCP> ENTERED finack");
        tcp.ReceiveNext++;
        SendAcknowledgement(tcp);
        socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpTimeWait;
        socket.State |= PicoSocketConstants.StateShutRemote;
        Linger(tcp);
        return 0;
    }

    private void ForceClosed(PicoSocket socket)
    {
        socket.State &= 0x00ff;
        socket.State |= PicoSocketConstants.StateTcpClosed;
        socket.State &= 0xff00;
        socket.State |= PicoSocketConstants.StateClosed;
        if (socket.TcpState == PicoSocketConstants.StateTcpEstablished)
        {
            socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
        }
        else
        {
            setError(PicoError.ConnectionReset);
            socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
            _sockets.Delete(socket);
        }
    }

    private static void WakeupPending(PicoSocket socket, ushort events) =>
        socket.Wakeup?.Invoke(events, socket);

    private int ReceiveReset(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        Log("TCP >>>>>>>>>>>>>> received RST <<<<<<<<<<<<<<<<<<<<");
        if (socket.TcpState == PicoSocketConstants.StateTcpSynSent)
        {
            if (unchecked(tcp.SendNext + 1u) == Acknowledgement(frame))
                ForceClosed(socket);
            else
            {
                Log("TCP RST> IGNORE");
                return 0;
            }
        }
        else
        {
            uint sequence = NetworkOrder(header->Sequence);
            uint windowEnd = unchecked((uint)(NetworkOrder(header->ReceiveWindow) << tcp.WindowScale) + tcp.ReceiveAcknowledged);
            if (sequence >= tcp.ReceiveAcknowledged && sequence <= windowEnd)
                ForceClosed(socket);
            else
            {
                Log("TCP RST> IGNORE");
                return 0;
            }
        }
        return 0;
    }

    private int ReceiveHalfOpen(PicoSocket socket, PicoFrame* frame)
    {
        SendAcknowledgement((TcpSocket)socket);
        return 0;
    }

    private int CloseConnection(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        if (PicoStack.CompareSequence(Sequence(frame), tcp.ReceiveNext) == 0)
        {
            tcp.ReceiveNext = unchecked(Sequence(frame) + 1u);
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpCloseWait;
            socket.State |= PicoSocketConstants.StateShutLocal;
            _sockets.Close(socket);
            return 1;
        }
        return 0;
    }

    private delegate int TcpAction(PicoTcp tcp, PicoSocket socket, PicoFrame* frame);

    private readonly record struct TcpActions(ushort State, TcpAction? Syn, TcpAction? SynAcknowledgement,
        TcpAction? Acknowledgement, TcpAction? Data, TcpAction? Fin, TcpAction? FinAcknowledgement, TcpAction? Reset);

    private static readonly TcpAction OnAcknowledgement = static (tcp, socket, frame) => tcp.ProcessAcknowledgement(socket, frame);
    private static readonly TcpAction OnData = static (tcp, socket, frame) => tcp.ReceiveData(socket, frame);
    private static readonly TcpAction OnCloseWait = static (tcp, socket, frame) => tcp.ReceiveCloseWait(socket, frame);
    private static readonly TcpAction OnReset = static (tcp, socket, frame) => tcp.ReceiveReset(socket, frame);
    private static readonly TcpAction SendResetAction = static (tcp, socket, frame) => tcp.SendReset((TcpSocket)socket, frame);
    private static readonly TcpAction OnFinAcknowledgement = static (tcp, socket, frame) => tcp.ReceiveFinAcknowledgement(socket, frame);

    private static readonly TcpActions[] StateActions =
    [
        new(PicoSocketConstants.StateTcpUndefined, null, null, null, null, null, null, null),
        new(PicoSocketConstants.StateTcpClosed, null, null, null, null, null, null, null),
        new(PicoSocketConstants.StateTcpListen, static (tcp, socket, frame) => tcp.ReceiveSyn((TcpSocket)socket, frame),
            null, null, null, null, null, null),
        new(PicoSocketConstants.StateTcpSynSent, null, static (tcp, socket, frame) => tcp.ReceiveSynAcknowledgement(socket, frame),
            null, null, null, null, OnReset),
        new(PicoSocketConstants.StateTcpSynReceived, static (tcp, socket, frame) => tcp.ReceiveRepeatedSyn((TcpSocket)socket, frame),
            null, static (tcp, socket, frame) => tcp.ReceiveFirstAcknowledgement(socket, frame),
            OnData, null, static (tcp, socket, frame) => tcp.CloseConnection(socket, frame), OnReset),
        new(PicoSocketConstants.StateTcpEstablished, static (tcp, socket, frame) => tcp.ReceiveHalfOpen(socket, frame),
            OnAcknowledgement, OnAcknowledgement, OnData, OnCloseWait, OnCloseWait, OnReset),
        new(PicoSocketConstants.StateTcpCloseWait, null, OnAcknowledgement, OnAcknowledgement,
            SendResetAction, OnCloseWait, OnCloseWait, OnReset),
        new(PicoSocketConstants.StateTcpLastAck, null, OnAcknowledgement,
            static (tcp, socket, frame) => tcp.ReceiveLastAcknowledgement(socket, frame),
            SendResetAction, SendResetAction, SendResetAction, OnReset),
        new(PicoSocketConstants.StateTcpFinWait1, null, OnAcknowledgement,
            static (tcp, socket, frame) => tcp.ReceiveFinWaitAcknowledgement(socket, frame),
            OnData, static (tcp, socket, frame) => tcp.ReceiveFin(socket, frame), OnFinAcknowledgement, OnReset),
        new(PicoSocketConstants.StateTcpFinWait2, null, OnAcknowledgement, OnAcknowledgement,
            OnData, static (tcp, socket, frame) => tcp.ReceiveFinWaitFin(socket, frame), OnFinAcknowledgement, OnReset),
        new(PicoSocketConstants.StateTcpClosing, null, OnAcknowledgement,
            static (tcp, socket, frame) => tcp.ReceiveClosingAcknowledgement(socket, frame),
            SendResetAction, SendResetAction, SendResetAction, OnReset),
        new(PicoSocketConstants.StateTcpTimeWait, null, null, null, SendResetAction, null, null, null)
    ];

    private static readonly byte[][] ValidFlags =
    [
        [0],
        [0],
        [Syn, Syn | Psh],
        [SynAck, Rst, RstAck, SynAck | Psh],
        [Syn, Ack, Psh, PshAck, FinAck, FinPshAck, Rst],
        [Syn, SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst, RstAck],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst],
        [SynAck, Ack, Psh, PshAck, Fin, FinAck, FinPshAck, Rst]
    ];

    private static bool InvalidFlags(PicoSocket socket, byte flags) =>
        flags == 0 || !ValidFlags[socket.State >> 8].AsSpan().Contains(flags);

    private int ActByFlags(TcpActions actions, PicoSocket socket, PicoFrame* frame, byte flags)
    {
        int result = 0;
        if (flags is Ack or PshAck)
            actions.Acknowledgement?.Invoke(this, socket, frame);

        if ((frame->PayloadLength > 0 || (flags & Psh) != 0) &&
            (socket.State & PicoSocketConstants.StateClosed) == 0 &&
            socket.TcpState != PicoSocketConstants.StateTcpListen)
        {
            result = frame->PayloadLength;
            actions.Data?.Invoke(this, socket, frame);
        }

        if (flags == Fin)
            actions.Fin?.Invoke(this, socket, frame);
        if (flags is FinAck or FinPshAck)
            actions.FinAcknowledgement?.Invoke(this, socket, frame);
        if ((flags & Rst) != 0)
            actions.Reset?.Invoke(this, socket, frame);

        return result;
    }

    internal int Input(PicoSocket socket, PicoFrame* frame)
    {
        try
        {
            var header = (PicoTcpHeader*)frame->TransportHeader;
            int result = 0;
            byte flags = header->Flags;
            TcpActions actions = StateActions[socket.State >> 8];
            int headerLength = (header->Length & 0xf0) >> 2;
            frame->Payload = frame->TransportHeader + headerLength;
            frame->PayloadLength = unchecked((ushort)(frame->TransportLength - headerLength));
            Log($"[tcp input] state: {socket.State >> 8} <-- local port:{NetworkOrder(header->Transport.DestinationPort)} remote port: {NetworkOrder(header->Transport.SourcePort)} seq: 0x{Sequence(frame):x8} ack: 0x{Acknowledgement(frame):x8} flags: 0x{flags:x2} t_len: {frame->TransportLength}, hdr: {headerLength} payload: {frame->PayloadLength}");
            if (frame->Payload + frame->PayloadLength > frame->Buffer + frame->BufferLength)
            {
                Log($"TCP> Invalid payload len {frame->PayloadLength:x4}");
                return -1;
            }

            frame->Socket = PicoSocketOperations.GetSocketIdentity(socket);
            socket.Timestamp = stack.TimeMilliseconds();
            if (InvalidFlags(socket, flags))
                ReplyReset(frame);
            else if (flags is Syn or (Syn | Psh))
                actions.Syn?.Invoke(this, socket, frame);
            else if (flags is SynAck or (SynAck | Psh))
                actions.SynAcknowledgement?.Invoke(this, socket, frame);
            else
                result = ActByFlags(actions, socket, frame, flags);

            if (socket.PendingEvents != 0)
                WakeupPending(socket, socket.PendingEvents);
            return result;
        }
        finally
        {
            PicoFrameOperations.Discard(frame);
        }
    }

    private uint FinishRead(TcpSocket socket, uint total)
    {
        SetReceiveSpace(socket);
        if (socket.ReceiveQueue.Size == 0)
            socket.PendingEvents &= unchecked((ushort)~PicoSocketConstants.EventRead);
        if (socket.RemoteClosed != 0)
        {
            socket.PendingEvents |= PicoSocketConstants.EventClose;
            socket.State &= 0x00ff;
            socket.State |= PicoSocketConstants.StateTcpCloseWait;
            socket.State |= PicoSocketConstants.StateShutRemote;
            socket.Wakeup?.Invoke(PicoSocketConstants.EventClose, socket);
        }
        return total;
    }

    private static uint ReadSegmentLength(InputSegment* segment, int offset, uint total, uint requested)
    {
        uint length;
        if (offset > 0)
        {
            if ((uint)offset > segment->PayloadLength)
                Log("FATAL TCP ERR: in_frame_off > f->payload_len");
            length = unchecked(segment->PayloadLength - (uint)offset);
        }
        else
        {
            length = segment->PayloadLength;
        }
        if (unchecked(length + total) > requested)
            length = unchecked(requested - total);
        return length;
    }

    internal uint Read(PicoSocket socket, void* buffer, uint length)
    {
        var tcp = (TcpSocket)socket;
        uint total = 0;
        while (total < length)
        {
            ReleaseUntil(tcp.ReceiveQueue, tcp.ReceiveProcessed);
            var segment = (InputSegment*)FirstSegment(tcp.ReceiveQueue);
            if (segment == null)
                return FinishRead(tcp, total);
            int offset = PicoStack.CompareSequence(tcp.ReceiveProcessed, segment->Sequence);
            if (offset < 0)
            {
                Log($"TCP> read hole beginning of data, {tcp.ReceiveProcessed:x8} - {segment->Sequence:x8}. rcv_nxt is {tcp.ReceiveNext:x8}");
                return FinishRead(tcp, total);
            }
            uint count = ReadSegmentLength(segment, offset, total, length);
            NativeMemory.Copy(segment->Payload + offset, (byte*)buffer + total, count);
            total = unchecked(total + count);
            tcp.ReceiveProcessed = unchecked(tcp.ReceiveProcessed + count);
            if (count == 0 || count == segment->PayloadLength)
                DiscardSegment(tcp.ReceiveQueue, segment);
        }
        return FinishRead(tcp, total);
    }

    private static void DiscardAllSegments(SegmentQueue queue)
    {
#if PICO_SUPPORT_MUTEX
        lock (Mutex)
#endif
        {
            foreach (PicoTreeNode node in queue.Pool.TraverseSafe())
            {
                if (node.Key is not nint key || key == 0)
                    break;
                queue.Pool.Delete(key);
                if (queue.IsInput)
                {
                    NativeMemory.Free(((InputSegment*)key)->Payload);
                    NativeMemory.Free((void*)key);
                }
                else
                {
                    PicoFrameOperations.Discard((PicoFrame*)key);
                }
            }
            queue.Frames = 0;
            queue.Size = 0;
        }
    }

    internal void CleanupQueues(PicoSocket socket)
    {
        var tcp = (TcpSocket)socket;
        stack.CancelTimer(tcp.RetransmissionTimer);
        stack.CancelTimer(tcp.KeepAliveTimer);
        stack.CancelTimer(tcp.FinTimer);
        tcp.RetransmissionTimer = 0;
        tcp.KeepAliveTimer = 0;
        tcp.FinTimer = 0;
        DiscardAllSegments(tcp.ReceiveQueue);
        DiscardAllSegments(tcp.SendQueue);
        DiscardAllSegments(tcp.HoldQueue);
    }

#if PICO_SUPPORT_IPV6
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Ipv6PseudoHeader
    {
        internal PicoIp6 Source;
        internal PicoIp6 Destination;
        internal uint Length;
        internal fixed byte Zero[3];
        internal byte NextHeader;
    }
#endif

    private static ushort NetworkOrder(ushort value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    private static uint NetworkOrder(uint value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    private static uint Sequence(PicoFrame* frame) =>
        frame == null ? 0 : NetworkOrder(((PicoTcpHeader*)frame->TransportHeader)->Sequence);

    private static int CompareInputSegments(object left, object right) =>
        PicoStack.CompareSequence(((InputSegment*)(nint)left)->Sequence, ((InputSegment*)(nint)right)->Sequence);

    private static InputSegment* SegmentFromFrame(PicoFrame* frame)
    {
        if (frame->PayloadLength == 0)
            return null;

        InputSegment* segment = null;
        try
        {
            segment = (InputSegment*)NativeMemory.AllocZeroed((nuint)sizeof(InputSegment));
            segment->Payload = (byte*)NativeMemory.AllocZeroed(frame->PayloadLength);
        }
        catch (OutOfMemoryException)
        {
            NativeMemory.Free(segment);
            return null;
        }

        segment->Sequence = Sequence(frame);
        segment->PayloadLength = frame->PayloadLength;
        NativeMemory.Copy(frame->Payload, segment->Payload, segment->PayloadLength);
        return segment;
    }

    private static int CompareSegments(object left, object right) =>
        PicoStack.CompareSequence(Sequence((PicoFrame*)(nint)left), Sequence((PicoFrame*)(nint)right));

    private static void* PeekSegment(SegmentQueue queue, uint sequence)
    {
        if (!queue.IsInput)
        {
            PicoTcpHeader header = new() { Sequence = NetworkOrder(sequence) };
            PicoFrame frame = new() { TransportHeader = (byte*)&header };
            return queue.Pool.FindKey((nint)(&frame)) is nint entry ? (void*)entry : null;
        }

        InputSegment segment = new() { Sequence = sequence };
        return queue.Pool.FindKey((nint)(&segment)) is nint found ? (void*)found : null;
    }

    private static void* FirstSegment(SegmentQueue queue) =>
        queue.Pool.First() is nint key ? (void*)key : null;

    private static void* NextSegment(SegmentQueue queue, void* current)
    {
        if (current == null)
            return null;
        if (queue.IsInput)
        {
            var input = (InputSegment*)current;
            return PeekSegment(queue, unchecked(input->Sequence + input->PayloadLength));
        }
        var frame = (PicoFrame*)current;
        return PeekSegment(queue, unchecked(Sequence(frame) + frame->PayloadLength));
    }

    private static ushort EnqueueSegmentLength(SegmentQueue queue, void* segment) =>
        queue.IsInput ? ((InputSegment*)segment)->PayloadLength : unchecked((ushort)((PicoFrame*)segment)->BufferLength);

    private static int EnqueueSegmentCore(SegmentQueue queue, void* segment, ushort length)
    {
#if PICO_SUPPORT_MUTEX
        lock (Mutex)
#endif
        {
            if (unchecked(queue.Size + length) > queue.MaximumSize)
                return 0;
            if (queue.Pool.Insert((nint)segment) is not null)
                return 0;
            queue.Size = unchecked(queue.Size + length);
            if (length > 0)
                queue.Frames++;
            return length;
        }
    }

    private static int EnqueueSegment(SegmentQueue queue, void* segment)
    {
        if (segment == null)
            return -1;
        ushort length = EnqueueSegmentLength(queue, segment);
        if (length == 0)
        {
            Log("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!! TRIED TO ENQUEUE INVALID SEGMENT!");
            return -1;
        }
        return EnqueueSegmentCore(queue, segment, length);
    }

    private static void DiscardSegment(SegmentQueue queue, void* segment)
    {
        ushort length = EnqueueSegmentLength(queue, segment);
#if PICO_SUPPORT_MUTEX
        lock (Mutex)
#endif
        {
            object? removed = queue.Pool.Delete((nint)segment);
            if (removed is not null)
            {
                queue.Size = unchecked(queue.Size - length);
                if (length > 0)
                    queue.Frames--;
            }
            if (removed is nint input && queue.IsInput)
            {
                NativeMemory.Free(((InputSegment*)input)->Payload);
                NativeMemory.Free((void*)input);
            }
            else
            {
                PicoFrameOperations.Discard((PicoFrame*)segment);
            }
        }
    }

    private static uint SegmentEnd(SegmentQueue queue, void* segment)
    {
        if (queue.IsInput)
        {
            var input = (InputSegment*)segment;
            return unchecked(input->Sequence + input->PayloadLength);
        }
        var frame = (PicoFrame*)segment;
        return unchecked(Sequence(frame) + frame->PayloadLength);
    }

    private static int ReleaseUntil(SegmentQueue queue, uint sequence)
    {
        void* head = FirstSegment(queue);
        int result = 0;
        while (head != null)
        {
            void* current = head;
            if (PicoStack.CompareSequence(SegmentEnd(queue, head), sequence) > 0)
                break;
            head = NextSegment(queue, current);
            DiscardSegment(queue, current);
            result++;
        }
        return result;
    }

    private static int ReleaseAllUntil(SegmentQueue queue, uint sequence, out ulong timestamp)
    {
        int result = 0;
        timestamp = 0;
        foreach (PicoTreeNode node in queue.Pool.TraverseSafe())
        {
            void* segment = (void*)(nint)node.Key!;
            int comparison = PicoStack.CompareSequence(SegmentEnd(queue, segment), sequence);
            if (comparison > 0)
                return result;
            if (comparison == 0 && !queue.IsInput)
                timestamp = ((PicoFrame*)segment)->Timestamp;
            DiscardSegment(queue, segment);
            result++;
        }
        return result;
    }

    private static uint Acknowledgement(PicoFrame* frame) =>
        frame == null ? 0 : NetworkOrder(((PicoTcpHeader*)frame->TransportHeader)->Acknowledgement);

    private static void PrepareSack(TcpSocket socket)
    {
        uint left = 0;
        uint right = 0;
        int count = 0;
        if (socket.Sacks is not null)
            return;

        var segment = (InputSegment*)FirstSegment(socket.ReceiveQueue);
        while (count < 3)
        {
            if (segment == null)
            {
                if (left != 0)
                {
                    SackBlock block;
                    try { block = new SackBlock(); }
                    catch (OutOfMemoryException) { break; }
                    block.Left = NetworkOrder(left);
                    block.Right = NetworkOrder(right);
                    count++;
                    block.Next = socket.Sacks;
                    socket.Sacks = block;
                    left = 0;
                    right = 0;
                }
                break;
            }

            if (segment->Sequence < socket.ReceiveNext)
            {
                segment = (InputSegment*)NextSegment(socket.ReceiveQueue, segment);
                continue;
            }

            if (left == 0)
            {
                left = segment->Sequence;
                right = unchecked(segment->Sequence + segment->PayloadLength);
                segment = (InputSegment*)NextSegment(socket.ReceiveQueue, segment);
                continue;
            }

            if (segment->Sequence == right)
            {
                right = unchecked(right + segment->PayloadLength);
                segment = (InputSegment*)NextSegment(socket.ReceiveQueue, segment);
                continue;
            }
            else
            {
                SackBlock block;
                try { block = new SackBlock(); }
                catch (OutOfMemoryException) { break; }
                block.Left = NetworkOrder(left);
                block.Right = NetworkOrder(right);
                count++;
                block.Next = socket.Sacks;
                socket.Sacks = block;
                left = 0;
                right = 0;
                segment = (InputSegment*)NextSegment(socket.ReceiveQueue, segment);
            }
        }
    }

    private int ReceiveExpectedData(TcpSocket socket, PicoFrame* frame)
    {
        if (PicoStack.CompareSequence(Sequence(frame), socket.ReceiveNext) == 0)
        {
            InputSegment* input = SegmentFromFrame(frame);
            if (input == null)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }

            if (EnqueueSegment(socket.ReceiveQueue, input) <= 0)
            {
                NativeMemory.Free(input->Payload);
                NativeMemory.Free(input);
                return -1;
            }
            else
            {
                socket.ReceiveNext = unchecked(Sequence(frame) + frame->PayloadLength);
                var next = (InputSegment*)PeekSegment(socket.ReceiveQueue, socket.ReceiveNext);
                while (next != null)
                {
                    Log($"scrolling rcv_nxt...{socket.ReceiveNext:x8}");
                    socket.ReceiveNext = unchecked(socket.ReceiveNext + next->PayloadLength);
                    next = (InputSegment*)PeekSegment(socket.ReceiveQueue, socket.ReceiveNext);
                }
                socket.PendingEvents |= PicoSocketConstants.EventRead;
            }
        }
        else
        {
            Log($"TCP> lo segment. Uninteresting retransmission. (exp: {socket.ReceiveNext:x} got: {Sequence(frame):x})");
        }

        return 0;
    }

    private int ReceiveHighData(TcpSocket socket, PicoFrame* frame)
    {
        Log($"TCP> hi segment. Possible packet loss. I'll dupack this. (exp: {socket.ReceiveNext:x} got: {Sequence(frame):x})");
        if (socket.SackEnabled != 0)
        {
            InputSegment* input = SegmentFromFrame(frame);
            if (input == null)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }

            if (EnqueueSegment(socket.ReceiveQueue, input) <= 0)
            {
                NativeMemory.Free(input->Payload);
                NativeMemory.Free(input);
                return -1;
            }

            PrepareSack(socket);
        }

        return 0;
    }

    private void AcknowledgeReceivedData(TcpSocket socket, PicoFrame* frame)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if (socket.TcpState is not (PicoSocketConstants.StateTcpCloseWait or PicoSocketConstants.StateTcpSynSent or
            PicoSocketConstants.StateTcpSynReceived) && (header->Flags & Rst) == 0)
            SendAcknowledgement(socket);
    }

    private int ReceiveData(PicoSocket socket, PicoFrame* frame)
    {
        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        int headerLength = (header->Length & 0xf0) >> 2;
        ushort payloadLength = unchecked((ushort)(frame->TransportLength - headerLength));

        if (headerLength <= frame->TransportLength)
        {
            if (ParseOptions(frame) < 0)
                return -1;
            frame->Payload = frame->TransportHeader + headerLength;
            frame->PayloadLength = payloadLength;
            Log($"TCP> Received segment. (exp: {tcp.ReceiveNext:x} got: {Sequence(frame):x})");

            int result;
            if (PicoStack.CompareSequence(Sequence(frame), tcp.ReceiveNext) <= 0)
                result = ReceiveExpectedData(tcp, frame);
            else
                result = ReceiveHighData(tcp, frame);

            AcknowledgeReceivedData(tcp, frame);
            return result;
        }

        Log($"TCP: invalid data in pkt len, exp: {headerLength}, got {frame->TransportLength}");
        return -1;
    }

    private static int AdvanceUnacknowledged(TcpSocket socket, PicoFrame* frame, out ulong timestamp)
    {
        int released = ReleaseAllUntil(socket.SendQueue, Acknowledgement(frame), out timestamp);
        if (released > 0)
            socket.PendingEvents |= PicoSocketConstants.EventWrite;
        return released;
    }

#if TCP_ACK_DBG
    private static void LogAcknowledgement(TcpSocket socket, PicoFrame* frame)
    {
        uint acknowledgement = Acknowledgement(frame);
        uint next = socket.SendNext;
        uint unacknowledged = 0;
        bool first = true;
        Trace.WriteLine("===================================");
        Trace.WriteLine($"Queue out ({socket.SendQueue.Size}/{socket.SendQueue.MaximumSize}). ACKED={acknowledgement:x8}");
        foreach (PicoTreeNode node in socket.SendQueue.Pool.Traverse())
        {
            var current = (PicoFrame*)(nint)node.Key!;
            uint sequence = Sequence(current);
            if (first)
            {
                first = false;
                unacknowledged = sequence;
            }
            string info = string.Empty;
            if (sequence == next)
                info += " SND_NXT";
            if (sequence == acknowledgement)
                info += " ACK";
            if (sequence == unacknowledged)
                info += " SND_UNA";
            if (sequence == socket.SendLast)
                info += " SND_LAST";
            Trace.WriteLine($"{sequence:x8} {current->PayloadLength}{info}");
        }
        Trace.WriteLine($"SND_NXT is {next:x8}, snd_LAST is {socket.SendLast:x8}");
        Trace.WriteLine("===================================");
        Trace.WriteLine("\n\n");
    }
#endif

    private int ProcessAcknowledgement(PicoSocket? socket, PicoFrame* frame)
    {
        if (frame == null || socket is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        var tcp = (TcpSocket)socket;
        var header = (PicoTcpHeader*)frame->TransportHeader;
        if ((header->Flags & Ack) == 0)
            return -1;

#if TCP_ACK_DBG
        LogAcknowledgement(tcp, frame);
#endif
        if (ParseOptions(frame) < 0)
            return -1;
        tcp.ReceiveWindow = NetworkOrder(header->ReceiveWindow);

        ushort acknowledged = unchecked((ushort)AdvanceUnacknowledged(tcp, frame, out ulong acknowledgedTimestamp));
        var unacknowledged = (PicoFrame*)FirstSegment(tcp.SendQueue);
        tcp.AcknowledgementTimestamp = stack.TimeMilliseconds();

        if (tcp.TransmissionMode == Blackout ||
            (tcp.TransmissionMode == WindowFull && (tcp.ReceiveWindow << tcp.ReceiveWindowScale) > tcp.Mss))
        {
            int previousMode = tcp.TransmissionMode;
            Log("Re-entering look-ahead...");
            tcp.TransmissionMode = Lookahead;
            tcp.Backoff = 0;
            if (previousMode == Blackout && acknowledged > 0 && unacknowledged != null)
            {
                tcp.SendNext = Sequence(unacknowledged);
                if (tcp.RetransmissionTimer != 0)
                    tcp.RetransmissionTimerDue = 0;
            }
        }

        if (acknowledged == 0 && frame->PayloadLength == 0 && tcp.InFlight > 0)
            tcp.InFlight--;

        if (unacknowledged == null || acknowledged > 0)
        {
            tcp.TransmissionMode = Lookahead;
            Log($"Mode: Look-ahead. In flight: {tcp.InFlight}/{tcp.CongestionWindow} buf: {tcp.SendQueue.Frames}");
            tcp.Backoff = 0;

            if (frame->Timestamp != 0)
            {
                uint roundTrip = TimeDifference(stack.TimeMilliseconds(), frame->Timestamp);
                if (roundTrip != 0)
                    UpdateRoundTripTime(tcp, roundTrip);
            }
            else if (acknowledgedTimestamp != 0)
            {
                uint roundTrip = TimeDifference(stack.TimeMilliseconds(), acknowledgedTimestamp);
                if (roundTrip != 0)
                    UpdateRoundTripTime(tcp, roundTrip);
            }

            Log($"TCP ACK> FRESH ACK {Acknowledgement(frame):x8} (acked {acknowledged}) Queue size: {tcp.SendQueue.Size}/{tcp.SendQueue.MaximumSize} frames: {tcp.SendQueue.Frames} cwnd: {tcp.CongestionWindow} in_flight: {tcp.InFlight} snd_una: {Sequence(unacknowledged)}");
            if (acknowledged > tcp.InFlight)
            {
                Log("WARNING: in flight < 0");
                tcp.InFlight = 0;
            }
            else
            {
                tcp.InFlight -= acknowledged;
            }
        }
        else if (tcp.SendOldAcknowledgement == Acknowledgement(frame) &&
                 (header->Flags & (Psh | Syn)) == 0 && frame->PayloadLength == 0 &&
                 Acknowledgement(frame) != tcp.SendNext)
        {
            if (tcp.TransmissionMode == WindowFull)
                tcp.TransmissionMode = Lookahead;
            if (tcp.TransmissionMode < Recover)
            {
                tcp.TransmissionMode++;
                Log($"Mode: DUPACK {tcp.TransmissionMode}, due to PURE ACK {Sequence(frame):x}, len = {frame->PayloadLength}");
                if (tcp.TransmissionMode == Recover)
                {
                    tcp.CongestionWindow = tcp.InFlight > InitialCongestionWindow
                        ? unchecked((ushort)tcp.InFlight)
                        : InitialCongestionWindow;
                    tcp.SendRetry = Sequence((PicoFrame*)FirstSegment(tcp.SendQueue));
                    if (tcp.SlowStartThreshold > tcp.CongestionWindow)
                        tcp.SlowStartThreshold >>= 2;
                    else
                        tcp.SlowStartThreshold = (ushort)(tcp.CongestionWindow >> 1);
                    if (tcp.SlowStartThreshold < 2)
                        tcp.SlowStartThreshold = 2;
                }
            }
            else if (tcp.TransmissionMode == Recover)
            {
                Log($"TCP RECOVER> DUPACK! snd_una: {Sequence((PicoFrame*)FirstSegment(tcp.SendQueue)):x8}, snd_nxt: {tcp.SendNext:x8}, acked now: {Acknowledgement(frame):x8}");
                if (tcp.InFlight <= tcp.CongestionWindow)
                {
                    var next = (PicoFrame*)PeekSegment(tcp.SendQueue, tcp.SendRetry);
                    if (next == null)
                        next = (PicoFrame*)FirstSegment(tcp.SendQueue);

                    while (next != null && (next->Flags & PicoFrame.Sacked) != 0 &&
                        next != (PicoFrame*)FirstSegment(tcp.SendQueue))
                    {
                        Log($"Skipping {Sequence(next):x8} because it is sacked.");
                        next = (PicoFrame*)NextSegment(tcp.SendQueue, next);
                    }
                    if (next != null && PicoStack.CompareSequence(Sequence(next), tcp.SendNext) > 0)
                        next = null;
                    if (next != null &&
                        PicoStack.CompareSequence(Sequence(next), Sequence((PicoFrame*)FirstSegment(tcp.SendQueue))) >
                        (tcp.ReceiveWindow << tcp.ReceiveWindowScale))
                    {
                        next = null;
                    }
                    if (next == null)
                        next = (PicoFrame*)FirstSegment(tcp.SendQueue);
                    if (next != null)
                    {
                        Retransmit(tcp, next);
                        tcp.SendRetry = Sequence(next);
                    }
                }

                if (++tcp.CongestionWindowCounter > 1)
                {
                    tcp.CongestionWindow--;
                    if (tcp.CongestionWindow < 2)
                        tcp.CongestionWindow = 2;
                    tcp.CongestionWindowCounter = 0;
                }
            }
            else
            {
                Log($"DUPACK in mode {tcp.TransmissionMode}");
            }
        }

        if ((header->Flags & (Psh | Syn)) == 0 && Acknowledgement(frame) == tcp.SendNext &&
            PicoStack.CompareSequence(Sequence(frame), tcp.ReceiveNext) < 0)
        {
            SendAcknowledgement(tcp);
        }

        CongestionControl(tcp);
        if (acknowledged > 0 && tcp.Wakeup is not null && tcp.SendQueue.Size < tcp.SendQueue.MaximumSize)
            tcp.Wakeup(PicoSocketConstants.EventWrite, tcp);

        if (PicoSocketTcp.IsNagleEnabled(tcp))
        {
            while (tcp.HoldQueue.Size != 0 && unchecked(tcp.SendQueue.MaximumSize - tcp.SendQueue.Size) >= tcp.Mss)
            {
                LogNagle("TCP_ACK - NAGLE add new segment");
                PicoFrame* combined = MakeHoldSegment(tcp);
                if (combined == null)
                    break;
                if (EnqueueSegment(tcp.SendQueue, combined) <= 0)
                    LogNagle("TCP_ACK - NAGLE FAILED to enqueue in out");
            }
        }

        Log($"TCP_CWND, {stack.TimeMilliseconds()}, {tcp.CongestionWindow}, {tcp.SlowStartThreshold}, {tcp.InFlight}");
        if (tcp.TransmissionMode == Lookahead && tcp.CongestionWindow >= tcp.InFlight &&
            tcp.SendNext > tcp.SendLastOutput)
        {
            Output(tcp, unchecked((int)(tcp.CongestionWindow - tcp.InFlight)));
        }

        AddRetransmissionTimer(tcp, 0);
        tcp.SendOldAcknowledgement = Acknowledgement(frame);
        return 0;
    }

    private static ushort TimeDifference(ulong a, ulong b) =>
        unchecked((ushort)(a >= b ? a - b : b - a));

    private static void UpdateRoundTripTime(TcpSocket socket, uint roundTrip)
    {
        uint previousAverage = socket.AverageRoundTripTime;
        uint previousVariance = socket.RoundTripVariance;
        if (previousAverage == 0)
        {
            socket.AverageRoundTripTime = roundTrip;
            socket.RoundTripVariance = roundTrip >> 1;
        }
        else
        {
            int delta = unchecked((int)socket.AverageRoundTripTime - (int)roundTrip);
            if (delta < 0)
                delta = unchecked(0 - delta);
            socket.RoundTripVariance = unchecked(((socket.RoundTripVariance << 2) - previousVariance + (uint)delta) >> 2);
            socket.AverageRoundTripTime = unchecked(((socket.AverageRoundTripTime << 3) - previousAverage + roundTrip) >> 3);
        }
        SetRetransmissionTimeout(socket, unchecked(socket.AverageRoundTripTime + (socket.RoundTripVariance << 2)));
        Log($"RTT CUR: {roundTrip} AVG: {socket.AverageRoundTripTime} RTTVAR: {socket.RoundTripVariance} RTO: {socket.RetransmissionTimeout}");
    }

    private void CongestionControl(TcpSocket socket)
    {
        if (socket.TransmissionMode > Lookahead)
            return;

        Log("Doing congestion control");
        if (socket.CongestionWindow < socket.SlowStartThreshold)
        {
            socket.CongestionWindow++;
        }
        else
        {
            socket.CongestionWindowCounter++;
            if (socket.CongestionWindowCounter >= socket.CongestionWindow)
            {
                socket.CongestionWindow++;
                socket.CongestionWindowCounter = 0;
            }
        }
        Log($"TCP_CWND, {stack.TimeMilliseconds()}, {socket.CongestionWindow}, {socket.SlowStartThreshold}, {socket.InFlight}");
    }

    private static void FirstTimeout(TcpSocket socket)
    {
        socket.TransmissionMode = Blackout;
        socket.CongestionWindow = InitialCongestionWindow;
        socket.InFlight = 0;
    }

    private int RetransmitOnTimeout(TcpSocket socket, PicoFrame* frame)
    {
        PicoFrame* copy = PicoFrameOperations.Copy(frame);
        if (copy == null)
        {
            AddRetransmissionTimer(socket, unchecked((socket.RetransmissionTimeout << socket.Backoff) + stack.TimeMilliseconds()));
            return -1;
        }
        copy->LocalIp = socket.LocalAddress.Ipv4;
        if (TcpOutput.Enqueue(copy) > 0)
        {
            socket.SendLastOutput = Sequence(copy);
            AddRetransmissionTimer(socket, unchecked((socket.RetransmissionTimeout << ++socket.Backoff) + stack.TimeMilliseconds()));
            Log($"TCP_CWND, {stack.TimeMilliseconds()}, {socket.CongestionWindow}, {socket.SlowStartThreshold}, {socket.InFlight}");
            Log($"Sending RTO! port {NetworkOrder(socket.RemotePort)}");
            return 1;
        }
        Log("RTO fail, retry!");
        AddRetransmissionTimer(socket, unchecked((socket.RetransmissionTimeout << socket.Backoff) + stack.TimeMilliseconds()));
        PicoFrameOperations.Discard(copy);
        return 0;
    }

    private void ProbeZeroWindow(TcpSocket socket)
    {
        Log("Sending probe!");
        SendProbe(socket);
        AddRetransmissionTimer(socket, unchecked((socket.RetransmissionTimeout << ++socket.Backoff) + stack.TimeMilliseconds()));
    }

    private static bool CanRetransmit(TcpSocket socket) =>
        socket.Network is not null &&
        socket.TcpState is PicoSocketConstants.StateTcpEstablished or PicoSocketConstants.StateTcpCloseWait &&
        socket.Backoff < MaximumRetransmissions;

    private int CheckRetransmissionQueue(TcpSocket socket)
    {
        var frame = (PicoFrame*)FirstSegment(socket.SendQueue);
        while (frame != null)
        {
            Log("Checking frame in queue");
            if (socket.TransmissionMode == WindowFull)
            {
                Log($"TCP BLACKOUT> TIMED OUT (output) frame {Sequence(frame):x8}, len={frame->PayloadLength} rto={socket.RetransmissionTimeout} Win full: true frame flags: {frame->Flags:x4}");
                ProbeZeroWindow(socket);
                return -1;
            }
            if (socket.TransmissionMode != Blackout)
                FirstTimeout(socket);
            AddHeader(socket, frame, stack.TimeMilliseconds());
            if (RetransmitOnTimeout(socket, frame) > 0)
                return -1;
            frame = (PicoFrame*)NextSegment(socket.SendQueue, frame);
        }
        if (socket.SendQueue.Size < socket.SendQueue.MaximumSize)
            socket.PendingEvents |= PicoSocketConstants.EventWrite;
        return 0;
    }

    private void RetransmissionTimedOut(TcpSocket socket, ulong now)
    {
        socket.RetransmissionTimer = 0;
        if (socket.RetransmissionTimerDue == 0)
            return;
        if (socket.RetransmissionTimerDue > now)
        {
            AddRetransmissionTimer(socket, socket.RetransmissionTimerDue);
            return;
        }
        Log($"TIMEOUT! backoff = {socket.Backoff}, rto: {socket.RetransmissionTimeout}, port: {NetworkOrder(socket.RemotePort)}");
        socket.RetransmissionTimerDue = 0;
        if (CanRetransmit(socket))
        {
            if (CheckRetransmissionQueue(socket) < 0)
                return;
        }
        else if (socket.Backoff >= MaximumRetransmissions &&
            socket.TcpState is PicoSocketConstants.StateTcpEstablished or PicoSocketConstants.StateTcpFinWait1 or
                PicoSocketConstants.StateTcpFinWait2 or PicoSocketConstants.StateTcpTimeWait or
                PicoSocketConstants.StateTcpCloseWait or PicoSocketConstants.StateTcpLastAck or PicoSocketConstants.StateTcpClosing)
        {
            Log("Connection timeout!");
            DiscardAllSegments(socket.SendQueue);
            socket.Wakeup?.Invoke(PicoSocketConstants.EventFin, socket);
            _sockets.Delete(socket);
        }
        else
        {
            Log("Retransmission not allowed, rescheduling");
        }
    }

    private void AddRetransmissionTimer(TcpSocket socket, ulong nextTimestamp)
    {
        ulong now = stack.TimeMilliseconds();
        ulong value = 0;
        if (nextTimestamp == 0)
        {
            foreach (PicoTreeNode node in socket.SendQueue.Pool.Traverse())
            {
                var frame = (PicoFrame*)(nint)node.Key!;
                if (nextTimestamp == 0 || (frame->Timestamp < nextTimestamp && frame->Timestamp > 0))
                {
                    nextTimestamp = frame->Timestamp;
                    value = unchecked(nextTimestamp + (socket.RetransmissionTimeout << socket.Backoff));
                }
            }
            if (nextTimestamp == 0)
            {
                socket.RetransmissionTimerDue = 0;
                return;
            }
            Log($"add_retransmission_timer: timestamp {unchecked((uint)(nextTimestamp - now))}, timeout {unchecked((uint)(value - now))}, rto {socket.RetransmissionTimeout << socket.Backoff}");
        }
        else
        {
            value = nextTimestamp;
        }
        socket.RetransmissionTimerDue = value > now ? value : unchecked(now + 1);
        if (socket.RetransmissionTimer == 0)
        {
            socket.RetransmissionTimer = stack.AddTimer(socket.RetransmissionTimerDue - now,
                (timestamp, _) => RetransmissionTimedOut(socket, timestamp), 0);
            if (socket.RetransmissionTimer == 0)
                Log("TCP: Failed to start retransmission timer");
            else
                Log($"Next timeout in {unchecked((uint)(socket.RetransmissionTimerDue - now))} msec");
        }
    }

    private int Retransmit(TcpSocket socket, PicoFrame* frame)
    {
        if (frame == null)
            return 0;
        Log($"TCP> RETRANS (by dupack) frame {Sequence(frame):x8}, len={frame->PayloadLength}");
        AddHeader(socket, frame, stack.TimeMilliseconds());
        PicoFrame* copy = PicoFrameOperations.Copy(frame);
        if (copy == null)
            return -1;
        copy->LocalIp = socket.LocalAddress.Ipv4;
        if (TcpOutput.Enqueue(copy) > 0)
        {
            socket.InFlight++;
            socket.SendLastOutput = Sequence(copy);
        }
        else
        {
            PicoFrameOperations.Discard(copy);
        }
        AddRetransmissionTimer(socket, unchecked(stack.TimeMilliseconds() + socket.RetransmissionTimeout));
        return frame->PayloadLength;
    }

    internal static ushort ChecksumIpv4(PicoFrame* frame)
    {
        PicoIpv4PseudoHeader pseudo;
        if (frame->Socket != null)
        {
            PicoSocket socket = PicoSocketOperations.ResolveSocket(frame->Socket);
            pseudo.Source = socket.LocalAddress.Ipv4;
            pseudo.Destination = socket.RemoteAddress.Ipv4;
        }
        else
        {
            var header = (PicoIpv4Header*)frame->NetworkHeader;
            pseudo.Source = header->Source;
            pseudo.Destination = header->Destination;
        }
        pseudo.Zeros = 0;
        pseudo.Protocol = PicoAddressing.ProtocolTcp;
        pseudo.Length = NetworkOrder(frame->TransportLength);
        return PicoFrameOperations.DualBufferChecksum(&pseudo, (uint)sizeof(PicoIpv4PseudoHeader),
            frame->TransportHeader, frame->TransportLength);
    }

#if PICO_SUPPORT_IPV6
    internal static ushort ChecksumIpv6(PicoFrame* frame)
    {
        Ipv6PseudoHeader pseudo = default;
        if (frame->Socket != null)
        {
            PicoSocket socket = PicoSocketOperations.ResolveSocket(frame->Socket);
            pseudo.Source = socket.LocalAddress.Ipv6;
            pseudo.Destination = socket.RemoteAddress.Ipv6;
        }
        else
        {
            const int sourceOffset = 8;
            const int destinationOffset = 24;
            pseudo.Source = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + sourceOffset);
            pseudo.Destination = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + destinationOffset);
        }
        pseudo.Length = NetworkOrder((uint)frame->TransportLength);
        pseudo.NextHeader = PicoAddressing.ProtocolTcp;
        return PicoFrameOperations.DualBufferChecksum(&pseudo, (uint)sizeof(Ipv6PseudoHeader),
            frame->TransportHeader, frame->TransportLength);
    }
#endif

    internal static ushort Checksum(PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        if (PicoProtocol.IsIpv4(frame) || (frame->Socket != null &&
            PicoSocketOperations.ResolveSocket(frame->Socket).Network?.Number == PicoAddressing.ProtocolIpv4))
            return ChecksumIpv4(frame);
#endif
#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame) || (frame->Socket != null &&
            PicoSocketOperations.ResolveSocket(frame->Socket).Network?.Number == PicoAddressing.ProtocolIpv6))
            return ChecksumIpv6(frame);
#endif
        return ushort.MaxValue;
    }

    private static void AddSackOption(TcpSocket socket, PicoFrame* frame, ushort flags, ref uint index)
    {
        if ((flags & Ack) != 0 && socket.SackEnabled != 0 && socket.Sacks is not null)
        {
            frame->Start[index++] = OptionSack;
            uint lengthOffset = index;
            frame->Start[index++] = OptionSackLength;
            while (socket.Sacks is { } block)
            {
                socket.Sacks = block.Next;
                Unsafe.WriteUnaligned(frame->Start + index, block.Left);
                Unsafe.WriteUnaligned(frame->Start + index + sizeof(uint), block.Right);
                index += 2u * sizeof(uint);
                frame->Start[lengthOffset] = unchecked((byte)(frame->Start[lengthOffset] + 2 * sizeof(uint)));
            }
        }
    }

    private static void AddOptions(TcpSocket socket, PicoFrame* frame, ushort flags, ushort size, ulong now)
    {
        uint timestamp = NetworkOrder(unchecked((uint)now));
        uint echoedTimestamp = NetworkOrder(socket.NextTimestamp);
        uint index = 0;
        frame->Start = frame->TransportHeader + HeaderSize;
        new Span<byte>(frame->Start, size).Fill(OptionNoop);

        if ((flags & Syn) != 0)
        {
            frame->Start[index++] = OptionMss;
            frame->Start[index++] = OptionMssLength;
            frame->Start[index++] = (byte)(socket.Mss >> 8);
            frame->Start[index++] = unchecked((byte)socket.Mss);
            frame->Start[index++] = OptionSackPermitted;
            frame->Start[index++] = OptionSackPermittedLength;
        }
#if PICO_USE_WSCALE
        frame->Start[index++] = OptionWindowScale;
        frame->Start[index++] = OptionWindowScaleLength;
        frame->Start[index++] = unchecked((byte)socket.WindowScale);
#endif
        if ((flags & Syn) != 0 || socket.TimestampEnabled != 0)
        {
            frame->Start[index++] = OptionTimestamp;
            frame->Start[index++] = OptionTimestampLength;
            Unsafe.WriteUnaligned(frame->Start + index, timestamp);
            index += sizeof(uint);
            Unsafe.WriteUnaligned(frame->Start + index, echoedTimestamp);
            index += sizeof(uint);
        }

        AddSackOption(socket, frame, flags, ref index);
        if (index < size)
            frame->Start[size - 1] = OptionEnd;
    }

    private static ushort FrameOptionsSize(PicoFrame* frame)
    {
        ushort size = 0;
#if PICO_USE_WSCALE
        size = unchecked((ushort)(size + OptionWindowScaleLength));
#endif
        if (frame->TransportFlagsSaved != 0)
            size = unchecked((ushort)(size + OptionTimestampLength));
        if (size != 0)
        {
            size = unchecked((ushort)(size + OptionEndLength));
            size = unchecked((ushort)((unchecked((ushort)(size + 3)) >> 2) << 2));
        }
        return size;
    }

    private static void AddFrameOptions(TcpSocket socket, PicoFrame* frame, ulong now)
    {
        uint timestamp = NetworkOrder(unchecked((uint)now));
        uint echoedTimestamp = NetworkOrder(socket.NextTimestamp);
        uint index = 0;
        ushort size = FrameOptionsSize(frame);
        frame->Start = frame->TransportHeader + HeaderSize;
        new Span<byte>(frame->Start, size).Fill(OptionNoop);
#if PICO_USE_WSCALE
        frame->Start[index++] = OptionWindowScale;
        frame->Start[index++] = OptionWindowScaleLength;
        frame->Start[index++] = unchecked((byte)socket.WindowScale);
#endif
        if (frame->TransportFlagsSaved != 0)
        {
            frame->Start[index++] = OptionTimestamp;
            frame->Start[index++] = OptionTimestampLength;
            Unsafe.WriteUnaligned(frame->Start + index, timestamp);
            index += sizeof(uint);
            Unsafe.WriteUnaligned(frame->Start + index, echoedTimestamp);
            index += sizeof(uint);
        }
        if (index < size)
            frame->Start[size - 1] = OptionEnd;
    }

    private static ushort OptionsSize(TcpSocket socket, ushort flags)
    {
        ushort size = 0;
        SackBlock? sack = socket.Sacks;
        if ((flags & Syn) != 0)
            size = OptionMssLength + OptionSackPermitted + OptionTimestampLength;
        else if (socket.TimestampEnabled != 0)
            size = unchecked((ushort)(size + OptionTimestampLength));
#if PICO_USE_WSCALE
        size = unchecked((ushort)(size + OptionWindowScaleLength));
#endif
        if ((flags & Ack) != 0 && socket.SackEnabled != 0 && sack is not null)
        {
            size = unchecked((ushort)(size + 2));
            while (sack is not null)
            {
                size = unchecked((ushort)(size + 2 * sizeof(uint)));
                sack = sack.Next;
            }
        }
        if (size != 0)
        {
            size = unchecked((ushort)(size + OptionEndLength));
            size = unchecked((ushort)(((size + 3) >> 2) << 2));
        }
        return size;
    }

    private static int MarkSack(PicoFrame* frame, uint start, uint end, ref ushort count)
    {
        uint sequence = Sequence(frame);
        int comparison = PicoStack.CompareSequence(sequence, start);
        if (comparison > 0)
            return 0;
        if (comparison == 0)
        {
            comparison = PicoStack.CompareSequence(unchecked(sequence + frame->PayloadLength), end);
            if (comparison > 0)
                Log("Invalid SACK: ignoring.");

            Log($"Marking (by SACK) segment {sequence:x8} BLK:[{start:x8}::{end:x8}]");
            frame->Flags |= PicoFrame.Sacked;
            count++;
        }
        return comparison;
    }

    private static void ProcessSack(TcpSocket socket, uint start, uint end)
    {
        ushort count = 0;
        foreach (PicoTreeNode node in socket.SendQueue.Pool.TraverseSafe())
        {
            if (MarkSack((PicoFrame*)(nint)node.Key!, start, end, ref count) == 0)
                break;
        }
        if (socket.TransmissionMode > Lookahead)
            socket.InFlight = socket.InFlight > count ? socket.InFlight - count : 0;
    }

    private static void AddHeader(TcpSocket socket, PicoFrame* frame, ulong now)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        frame->Timestamp = now;
        AddOptions(socket, frame, 0, unchecked((ushort)(frame->TransportLength - frame->PayloadLength - HeaderSize)), now);
        header->ReceiveWindow = NetworkOrder(socket.Window);
        header->Flags |= Psh | Ack;
        header->Acknowledgement = NetworkOrder(socket.ReceiveNext);
        header->Checksum = 0;
        header->Checksum = NetworkOrder(Checksum(frame));
    }

    private static void ReceiveSack(TcpSocket socket, ReadOnlySpan<byte> data)
    {
        if (data.Length % 8 != 0)
        {
            Log("SACK: Invalid len.");
            return;
        }
        for (int index = 0; index < data.Length; index += 8)
        {
            uint start = BinaryPrimitives.ReadUInt32BigEndian(data[index..]);
            uint end = BinaryPrimitives.ReadUInt32BigEndian(data[(index + 4)..]);
            ProcessSack(socket, start, end);
        }
    }

    private static void ParseWindowScale(TcpSocket socket, ReadOnlySpan<byte> data)
    {
        if (data.Length != OptionWindowScaleLength - 2)
            return;
        socket.ReceiveWindowScale = data[0];
        LogOptions($"TCP Window scale: received {socket.ReceiveWindowScale}");
    }

    private static void ParseSackPermitted(TcpSocket socket, PicoTcpHeader* header, ReadOnlySpan<byte> data)
    {
        if (data.Length == OptionSackPermittedLength - 2 && (header->Flags & Syn) != 0)
            socket.SackEnabled = 1;
    }

    private static void ParseMss(TcpSocket socket, ReadOnlySpan<byte> data)
    {
        if (data.Length != OptionMssLength - 2)
            return;
        socket.MssEnabled = 1;
        ushort mss = BinaryPrimitives.ReadUInt16BigEndian(data);
        if (socket.Mss > mss)
            socket.Mss = mss;
    }

    private static void ParseTimestamp(TcpSocket socket, PicoFrame* frame, ReadOnlySpan<byte> data)
    {
        if (data.Length != OptionTimestampLength - 2)
            return;
        socket.TimestampEnabled = 1;
        uint timestamp = BinaryPrimitives.ReadUInt32BigEndian(data);
        frame->Timestamp = BinaryPrimitives.ReadUInt32BigEndian(data[sizeof(uint)..]);
        socket.NextTimestamp = timestamp;
    }

    private static int ParseOptions(PicoFrame* frame)
    {
        var socket = (TcpSocket)PicoSocketOperations.ResolveSocket(frame->Socket);
        var header = (PicoTcpHeader*)frame->TransportHeader;
        byte* optionsStart = frame->TransportHeader + HeaderSize;
        frame->Timestamp = 0;
        long bytesAvailable = frame->Buffer + frame->BufferLength - optionsStart;
        int headerLength = (header->Length & 0xf0) >> 2;
        long length = Math.Min(Math.Min(frame->TransportLength, headerLength) - HeaderSize, bytesAvailable);
        if (frame->Payload != null)
            length = Math.Min(length, frame->Payload - optionsStart);
        if (length <= 0)
            return 0;

        ReadOnlySpan<byte> options = new(optionsStart, (int)length);
        int index = 0;
        while (index < options.Length)
        {
            byte kind = options[index++];
            if (kind is OptionNoop or OptionEnd)
                continue;
            if (index >= options.Length)
                return -1;
            int size = options[index++];
            if (size < 2 || size - 2 > options.Length - index)
                return -1;

            LogOptions($"Received option '{kind}', len = {size}");
            ReadOnlySpan<byte> data = options.Slice(index, size - 2);
            index += size - 2;
            switch (kind)
            {
                case OptionWindowScale:
                    ParseWindowScale(socket, data);
                    break;
                case OptionSackPermitted:
                    ParseSackPermitted(socket, header, data);
                    break;
                case OptionMss:
                    ParseMss(socket, data);
                    break;
                case OptionTimestamp:
                    ParseTimestamp(socket, frame, data);
                    break;
                case OptionSack:
                    ReceiveSack(socket, data);
                    break;
                default:
                    LogOptions($"TCP: received unsupported option {kind}");
                    break;
            }
        }
        return 0;
    }

    internal int Output(PicoSocket socket, int loopScore)
    {
        var tcp = (TcpSocket)socket;
        int sent = 0;
        int dataSent = 0;
        var unacknowledged = (PicoFrame*)FirstSegment(tcp.SendQueue);
        var frame = (PicoFrame*)PeekSegment(tcp.SendQueue, tcp.SendNext);

        while (frame != null && tcp.CongestionWindow >= tcp.InFlight)
        {
            frame->Timestamp = stack.TimeMilliseconds();
            AddFrameOptions(tcp, frame, stack.TimeMilliseconds());
            int sequenceDifference = PicoStack.CompareSequence(Sequence(frame), Sequence(unacknowledged));
            if (sequenceDifference < 0)
            {
                Log(">>> FATAL: seq diff is negative!");
                break;
            }

            uint receiveWindow = unchecked((uint)(tcp.ReceiveWindow << tcp.ReceiveWindowScale));
            if ((uint)sequenceDifference >= receiveWindow)
            {
                if (tcp.TransmissionMode == Lookahead)
                {
                    Log($"TCP> RIGHT SIZING (rwnd: {receiveWindow}, frame len: {frame->PayloadLength}");
                    Log("In window full...");
                    tcp.SendNext = Sequence(frame);
                    tcp.TransmissionMode = WindowFull;
                }
                break;
            }

            if (unchecked((uint)(sequenceDifference + frame->PayloadLength)) > receiveWindow)
            {
                frame = SplitSegment(tcp, frame, unchecked((ushort)(receiveWindow - sequenceDifference)));
                if (frame == null)
                    break;

                unacknowledged = (PicoFrame*)FirstSegment(tcp.SendQueue);
                tcp.CongestionWindow = unchecked((ushort)tcp.InFlight);
                if (tcp.CongestionWindow < 1)
                    tcp.CongestionWindow = 1;
            }

            Log($"TCP> DEQUEUED (for output) frame {Sequence(frame):x8}, acks {Acknowledgement(frame):x8} len= {frame->PayloadLength}, remaining frames {tcp.SendQueue.Frames}");
            SendSegment(tcp, frame);
            sent++;
            loopScore--;
            tcp.SendLastOutput = Sequence(frame);
            if (loopScore < 1)
                break;

            if (frame->PayloadLength > 0)
            {
                dataSent++;
                frame = (PicoFrame*)NextSegment(tcp.SendQueue, frame);
            }
            else
            {
                frame = null;
            }
        }
        if (sent > 0 && dataSent > 0)
            SetRetransmissionTimeout(tcp, tcp.RetransmissionTimeout);
        if (sent > 0)
            AddRetransmissionTimer(tcp, 0);

        if (tcp.SendQueue.Frames == 0 && (socket.State & PicoSocketConstants.StateShutLocal) != 0)
        {
            if (!CheckLocalClosing(tcp))
                CheckRemoteClosing(tcp);
        }
        return loopScore;
    }

    private PicoFrame* SplitSegment(TcpSocket socket, PicoFrame* frame, ushort size)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        ushort overhead = Overhead(socket);
        ushort originalSize = frame->PayloadLength;
        if (size >= originalSize)
            return frame;

        ushort firstSize = size;
        ushort secondSize = (ushort)(originalSize - size);
        PicoFrame* first = _sockets.AllocateFrame(socket, _sockets.GetSocketDevice(socket),
            unchecked((ushort)(firstSize + overhead)));
        PicoFrame* second = _sockets.AllocateFrame(socket, _sockets.GetSocketDevice(socket),
            unchecked((ushort)(secondSize + overhead)));
        if (first == null || second == null)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }

        first->Payload += overhead;
        first->PayloadLength = unchecked((ushort)(first->PayloadLength - overhead));
        second->Payload += overhead;
        second->PayloadLength = unchecked((ushort)(second->PayloadLength - overhead));

        var firstHeader = (PicoTcpHeader*)first->TransportHeader;
        var secondHeader = (PicoTcpHeader*)second->TransportHeader;
        Buffer.MemoryCopy(frame->Payload, first->Payload, firstSize, firstSize);
        Buffer.MemoryCopy(frame->Payload + firstSize, second->Payload, secondSize, secondSize);
        *firstHeader = *header;
        *secondHeader = *header;
        secondHeader->Sequence = NetworkOrder(unchecked(Sequence(frame) + firstSize));

        UpdateFlags(first, socket);
        UpdateFlags(second, socket);
        AddFrameOptions(socket, first, stack.TimeMilliseconds());
        AddFrameOptions(socket, second, stack.TimeMilliseconds());
        DiscardSegment(socket.SendQueue, frame);

        if (EnqueueSegment(socket.SendQueue, second) < 0)
        {
            Log("Discarding invalid segment");
            PicoFrameOperations.Discard(second);
            second = null;
        }
        if (EnqueueSegment(socket.SendQueue, first) < 0)
        {
            Log("Discarding invalid segment f1");
            PicoFrameOperations.Discard(first);
            if (second != null)
                DiscardSegment(socket.SendQueue, second);
            return null;
        }
        return first;
    }

    private PicoFrame* MakeHoldSegment(TcpSocket socket)
    {
        ushort offset = Overhead(socket);
        var held = (PicoFrame*)FirstSegment(socket.HoldQueue);
        ushort totalLength = held->PayloadLength;
        held = (PicoFrame*)NextSegment(socket.HoldQueue, held);
        while (held != null && totalLength + held->PayloadLength <= socket.Mss)
        {
            totalLength = (ushort)(totalLength + held->PayloadLength);
            held = (PicoFrame*)NextSegment(socket.HoldQueue, held);
            if (held == null)
                break;
        }

        PicoFrame* frame = _sockets.AllocateFrame(socket, _sockets.GetSocketDevice(socket),
            unchecked((ushort)(offset + totalLength)));
        if (frame == null)
        {
            setError(PicoError.OutOfMemory);
            return frame;
        }

        UpdateFlags(frame, socket);
        var header = (PicoTcpHeader*)frame->TransportHeader;
        frame->Payload += offset;
        frame->PayloadLength = unchecked((ushort)(frame->PayloadLength - offset));
        frame->Socket = PicoSocketOperations.GetSocketIdentity(socket);

        held = (PicoFrame*)FirstSegment(socket.HoldQueue);
        header->Sequence = ((PicoTcpHeader*)held->TransportHeader)->Sequence;
        header->Transport.SourcePort = socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        ushort copiedLength = 0;
        ushort segments = 0;
        while (held != null && copiedLength + held->PayloadLength <= socket.Mss)
        {
            segments++;
            Buffer.MemoryCopy(held->Payload, frame->Payload + copiedLength,
                totalLength - copiedLength, held->PayloadLength);
            copiedLength = (ushort)(copiedLength + held->PayloadLength);
            DiscardSegment(socket.HoldQueue, held);
            held = (PicoFrame*)FirstSegment(socket.HoldQueue);
        }
        header->Length = unchecked((byte)(((frame->Payload - frame->TransportHeader) << 2) | (sbyte)socket.Jumbo));

        LogNagle($"NAGLE make - joined {segments} segments, len {copiedLength} bytes");
        AddFrameOptions(socket, frame, stack.TimeMilliseconds());
        return frame;
    }

    private static int EnqueueNagle(TcpSocket socket, PicoFrame* frame)
    {
        if (EnqueueSegment(socket.SendQueue, frame) > 0)
        {
            LogNagle($"TCP_PUSH - NAGLE - Pushing segment {socket.SendLast + 1:x8}, len {frame->PayloadLength:x8} to socket");
            socket.SendLast = unchecked(socket.SendLast + frame->PayloadLength);
            return frame->PayloadLength;
        }
        Log("Enqueue failed.");
        return 0;
    }

    private int HoldNagle(TcpSocket socket, PicoFrame* frame)
    {
        uint totalLength = unchecked(frame->PayloadLength + socket.HoldQueue.Size);
        if (totalLength >= socket.Mss && unchecked(socket.SendQueue.MaximumSize - socket.SendQueue.Size) >= socket.Mss)
        {
            PicoFrame* combined;
            if (EnqueueSegment(socket.HoldQueue, frame) > 0)
            {
                LogNagle($"TCP_PUSH - NAGLE - Pushed into hold, make new (enqueued frames out {socket.SendQueue.Frames})");
                socket.SendLast = unchecked(socket.SendLast + frame->PayloadLength);
                combined = MakeHoldSegment(socket);
            }
            else
            {
                LogNagle("TCP_PUSH - NAGLE - enqueue hold failed 1");
                return 0;
            }
            if (combined != null && EnqueueSegment(socket.SendQueue, combined) > 0)
                return combined->PayloadLength;

            LogNagle($"TCP_PUSH - NAGLE - enqueue out failed, f_new = {(nint)combined:x}");
            return -1;
        }
        if (EnqueueSegment(socket.HoldQueue, frame) > 0)
        {
            LogNagle($"TCP_PUSH - NAGLE - Pushed into hold (enqueued frames out {socket.SendQueue.Frames})");
            socket.SendLast = unchecked(socket.SendLast + frame->PayloadLength);
            return frame->PayloadLength;
        }
        setError(PicoError.Again);
        LogNagle("TCP_PUSH - NAGLE - enqueue hold failed 2");
        return 0;
    }

    private int PushNagle(TcpSocket socket, PicoFrame* frame)
    {
        if (socket.InFlight == 0 && socket.SendQueue.Size == 0 && socket.HoldQueue.Size == 0)
            return EnqueueNagle(socket, frame);
        return HoldNagle(socket, frame);
    }

    internal int Push(PicoProtocol protocol, PicoFrame* frame)
    {
        var header = (PicoTcpHeader*)frame->TransportHeader;
        var socket = (TcpSocket)PicoSocketOperations.ResolveSocket(frame->Socket)!;
        setError(PicoError.NoError);
        header->Transport.SourcePort = frame->LocalPort != 0 ? frame->LocalPort : socket.LocalPort;
        header->Transport.DestinationPort = socket.RemotePort;
        header->Sequence = NetworkOrder(unchecked(socket.SendLast + 1));
        header->Length = unchecked((byte)(((frame->Payload - frame->TransportHeader) << 2) | (sbyte)socket.Jumbo));

        if (frame->PayloadLength > unchecked(socket.SendQueue.MaximumSize - socket.SendQueue.Size))
            socket.PendingEvents &= unchecked((ushort)~PicoSocketConstants.EventWrite);

        if (!PicoSocketTcp.IsNagleEnabled(socket))
        {
            if (EnqueueSegment(socket.SendQueue, frame) > 0)
            {
                LogNagle($"TCP_PUSH - NO NAGLE - Pushing segment {socket.SendLast + 1:x8}, len {frame->PayloadLength:x8} to socket");
                socket.SendLast = unchecked(socket.SendLast + frame->PayloadLength);
                return frame->PayloadLength;
            }
            Log("Enqueue failed.");
            return 0;
        }
        return PushNagle(socket, frame);
    }

    [Conditional("PICO_TCP_DEBUG_NAGLE")]
    private static void LogNagle(string message) => Trace.WriteLine(message);

    internal static ushort Overhead(PicoSocket? socket) =>
        socket is null ? (ushort)0 : unchecked((ushort)(HeaderSize + OptionsSize((TcpSocket)socket, 0)));

    internal static int IsReceiveQueueEmpty(PicoSocket socket) =>
        ((TcpSocket)socket).ReceiveQueue.Frames == 0 ? 1 : 0;

    internal static int SetReceiveBufferSize(PicoSocket socket, uint size)
    {
        ((TcpSocket)socket).ReceiveQueue.MaximumSize = size;
        return 0;
    }

    internal static int SetSendBufferSize(PicoSocket socket, uint size)
    {
        ((TcpSocket)socket).SendQueue.MaximumSize = size;
        return 0;
    }

    internal static int GetReceiveBufferSize(PicoSocket socket, uint* size)
    {
        *size = ((TcpSocket)socket).ReceiveQueue.MaximumSize;
        return 0;
    }

    internal static int GetSendBufferSpace(PicoSocket socket, uint* size)
    {
        SegmentQueue queue = ((TcpSocket)socket).SendQueue;
        *size = unchecked(queue.MaximumSize - queue.Size);
        return 0;
    }

    internal static int GetSendBufferSize(PicoSocket socket, uint* size)
    {
        *size = ((TcpSocket)socket).SendQueue.MaximumSize;
        return 0;
    }

    internal static int SetKeepAliveProbes(PicoSocket socket, uint count)
    {
        ((TcpSocket)socket).KeepAliveProbes = count;
        return 0;
    }

    internal static int SetKeepAliveInterval(PicoSocket socket, uint interval)
    {
        ((TcpSocket)socket).KeepAliveInterval = interval;
        return 0;
    }

    internal static int SetKeepAliveTime(PicoSocket socket, uint time)
    {
        ((TcpSocket)socket).KeepAliveTime = time;
        return 0;
    }

    internal static int SetLinger(PicoSocket socket, uint timeout)
    {
        ((TcpSocket)socket).LingerTimeout = timeout;
        return 0;
    }

    internal static void UpdateFlags(PicoFrame* frame, PicoSocket socket) =>
        frame->TransportFlagsSaved = ((TcpSocket)socket).TimestampEnabled;

    [Conditional("DEBUG_TCP_GENERAL")]
    private static void Log(string message) => Trace.WriteLine(message);

    [Conditional("DEBUG_TCP_OPTIONS")]
    private static void LogOptions(string message) => Trace.WriteLine(message);
}
#endif
