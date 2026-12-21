using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DcNetService(Action<bool> setNetworkState, Func<string> readGameId, DreamcastNetwork network, string server = "", IPAddress? localAddress = null) : INetworkSession
{
    private const string DefaultHost = "dcnet.flyca.st";
    private const int PppPort = 7654;
    private const int EthernetPort = 7655;
    private const int PowerSmashPppPort = 7656;
    private const int MaxEthernetFrameSize = 1514;
    private const uint DiscoveryMagic = 0xDC15C001;
    private const byte Ping = 1;
    private const byte Pong = 2;
    private const byte Discover = 3;
    private readonly ConcurrentQueue<byte> _toModem = new();
    private CancellationTokenSource? _cancellation;
    private Task? _worker;
    private SendBuffer? _pppSocket;
    private SendBuffer? _ethernetSocket;

    public bool Start()
    {
        setNetworkState(true);
        StartThread();
        return true;
    }

    private void StartThread()
    {
        if (_worker is not null)
            return;

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        bool ethernet = network.BroadbandAdapterEnabled;
        bool powerSmash = readGameId() is DreamcastNetworkDiagnostics.StartThreadMessage0 or DreamcastNetworkDiagnostics.StartThreadMessage1 or DreamcastNetworkDiagnostics.StartThreadMessage2 or DreamcastNetworkDiagnostics.StartThreadMessage3;
        _worker = Task.Run(() => RunAsync(ethernet, powerSmash, cancellation.Token));
    }

    public void Stop()
    {
        try
        {
            if (_worker is not null)
            {
                try
                {
                    _cancellation!.Cancel();
                    _worker.GetAwaiter().GetResult();
                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate(DreamcastNetworkDiagnostics.StopMessage4), 3000);
                }
                finally
                {
                    _worker = null;
                    _cancellation!.Dispose();
                    _cancellation = null;
                }
            }
        }
        finally
        {
            setNetworkState(false);
        }
    }

    public void Dispose()
    {
        if (_worker is not null)
            Stop();
    }

    public void WriteModem(byte value) => Volatile.Read(ref _pppSocket)?.Post([value], ethernet: false);

    public int ReadModem() => _toModem.TryDequeue(out byte value) ? value : -1;

    public int ModemAvailable() => _toModem.Count;

    public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        if (frame.Length >= 0x11d
            && BinaryPrimitives.ReadUInt16BigEndian(frame[0xc..]) == 0x0800
            && frame[0x17] == 0x11
            && BinaryPrimitives.ReadUInt16BigEndian(frame[0x22..]) == 68
            && BinaryPrimitives.ReadUInt16BigEndian(frame[0x24..]) == 67)
        {
            for (int offset = 0x11a; offset + 2 < frame.Length && frame[offset] != 0xff; offset += frame[offset + 1] + 2)
            {
                if (frame[offset] == 53 && frame[offset + 2] == 7)
                {
                    Stop();
                    return;
                }
            }
        }

        SendBuffer? socket = Volatile.Read(ref _ethernetSocket);
        if (socket is null)
            StartThread();
        else
            socket.Post(frame, ethernet: true);
    }

    private async Task RunAsync(bool ethernet, bool powerSmash, CancellationToken cancellation)
    {
        _toModem.Clear();
        try
        {
            (IPAddress? address, string name) = (null, server);
            if (server.Length == 0)
            {
                try
                {
                    (address, name) = await FindAccessPointAsync(cancellation).ConfigureAwait(false);
                }
                catch (SocketException exception)
                {
                    Debug.WriteLine($"{DreamcastNetworkDiagnostics.RunAsyncMessage5}{exception.Message}");
                }
            }

            int port = ethernet ? EthernetPort : powerSmash ? PowerSmashPppPort : PppPort;
            address ??= (await Dns.GetHostAddressesAsync(server.Length == 0 ? DefaultHost : server,
                localAddress?.AddressFamily ?? AddressFamily.Unspecified, cancellation)
                .ConfigureAwait(false)).FirstOrDefault() ?? throw new SocketException((int)SocketError.HostNotFound);

            var client = new TcpClient(address.AddressFamily);
            try
            {
                if (localAddress is not null)
                    client.Client.Bind(new IPEndPoint(localAddress, 0));
                await client.ConnectAsync(address, port, cancellation).ConfigureAwait(false);
                string message = ethernet ? DreamcastNetworkDiagnostics.RunAsyncMessage6 : DreamcastNetworkDiagnostics.RunAsyncMessage7;
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate(message), 5000, name);
                NetworkStream stream = client.GetStream();
                using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                using var capture = new WiresharkCapture();
                using var sendBuffer = new SendBuffer(ethernet, capture);
                if (ethernet)
                {
                    sendBuffer.Post([(byte)'D', (byte)'C', (byte)'N', (byte)'E', (byte)'T', 1], ethernet: true);
                    Volatile.Write(ref _ethernetSocket, sendBuffer);
                }
                else
                {
                    Volatile.Write(ref _pppSocket, sendBuffer);
                }

                Task receive = ethernet
                    ? ReceiveEthernetAsync(stream, capture, connection.Token)
                    : ReceivePppAsync(stream, powerSmash, capture, connection.Token);
                Task send = sendBuffer.SendAsync(stream, connection.Token);
                Task stopped = await Task.WhenAny(receive, send).ConfigureAwait(false);
                try
                {
                    await stopped.ConfigureAwait(false);
                }
                finally
                {
                    connection.Cancel();
                    try
                    {
                        await (stopped == receive ? send : receive).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (connection.IsCancellationRequested) { }
                }
            }
            finally
            {
                Volatile.Write(ref _pppSocket, null);
                Volatile.Write(ref _ethernetSocket, null);
                client.Dispose();
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (SocketException exception)
        {
            Debug.WriteLine($"{DreamcastNetworkDiagnostics.RunAsyncMessage8}{exception.Message}");
            Sh4HostNotifications.Notify(Sh4HostNotifications.Translate(DreamcastNetworkDiagnostics.RunAsyncMessage9), 8000, exception.Message);
        }
        catch (IOException exception)
        {
            Debug.WriteLine($"{DreamcastNetworkDiagnostics.RunAsyncMessage10}{exception.Message}");
        }
    }

    private async Task ReceivePppAsync(NetworkStream stream, bool powerSmash, WiresharkCapture capture, CancellationToken cancellation)
    {
        byte[] buffer = new byte[1542];
        int buffered = 0;
        bool framed = false;
        while (true)
        {
            int count = await stream.ReadAsync(buffer.AsMemory(buffered), cancellation).ConfigureAwait(false);
            if (count == 0)
                return;
            buffered += count;
            if (!framed)
            {
                capture.Ppp(buffer.AsSpan(0, buffered), false);
                for (int i = 0; i < buffered; i++)
                    _toModem.Enqueue(buffer[i]);
                buffered = 0;
                framed = powerSmash;
                continue;
            }

            while (buffered > 1)
            {
                int flag = Array.IndexOf(buffer, (byte)'~', 1, buffered - 1);
                if (flag < 0)
                    break;
                capture.Ppp(buffer.AsSpan(0, flag + 1), false);
                if (buffer[0] != '~')
                    _toModem.Enqueue((byte)'~');
                for (int i = 0; i <= flag; i++)
                    _toModem.Enqueue(buffer[i]);
                buffered -= flag + 1;
                Array.Copy(buffer, flag + 1, buffer, 0, buffered);
            }
            if (buffered == buffer.Length)
                return;
        }
    }

    private async Task ReceiveEthernetAsync(NetworkStream stream, WiresharkCapture capture, CancellationToken cancellation)
    {
        byte[] length = new byte[2];
        byte[] frame = new byte[MaxEthernetFrameSize];
        while (true)
        {
            await stream.ReadExactlyAsync(length, cancellation).ConfigureAwait(false);
            int frameLength = BinaryPrimitives.ReadUInt16LittleEndian(length);
            if (frameLength > MaxEthernetFrameSize)
            {
                Debug.WriteLine($"{DreamcastNetworkDiagnostics.ReceiveEthernetAsyncMessage11}{frameLength}");
                return;
            }
            await stream.ReadExactlyAsync(frame.AsMemory(0, frameLength), cancellation).ConfigureAwait(false);
            capture.Ethernet(frame.AsSpan(0, frameLength));
            network.ReceiveBroadbandFrame(frame.AsSpan(0, frameLength));
        }
    }

    private async Task<(IPAddress, string)> FindAccessPointAsync(CancellationToken cancellation)
    {
        IPAddress address = (await Dns.GetHostAddressesAsync(DefaultHost, AddressFamily.InterNetwork, cancellation)
            .ConfigureAwait(false)).FirstOrDefault() ?? throw new SocketException((int)SocketError.HostNotFound);
        var mainEndpoint = new IPEndPoint(address, EthernetPort);
        var points = new List<AccessPoint>();
        using var socket = new UdpClient(AddressFamily.InterNetwork);
        if (localAddress is not null)
            socket.Client.Bind(new IPEndPoint(localAddress, 0));
        await socket.SendAsync(DiscoveryPacket(Discover), mainEndpoint, cancellation).ConfigureAwait(false);

        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(500);
            try
            {
                if (attempt != 0)
                {
                    foreach (AccessPoint point in points)
                        if (point.Count == 0)
                            await socket.SendAsync(DiscoveryPacket(Ping), point.Endpoint, timeout.Token).ConfigureAwait(false);
                }

                while (true)
                {
                    UdpReceiveResult packet = await socket.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                    byte[] data = packet.Buffer;
                    if (points.Count == 0)
                    {
                        if (!packet.RemoteEndPoint.Equals(mainEndpoint) || data.Length < 5 || data.Length > 512
                            || BinaryPrimitives.ReadUInt32LittleEndian(data) != DiscoveryMagic || data[4] != Discover)
                            continue;
                        for (int i = 5; i + 5 <= data.Length;)
                        {
                            int nameLength = data[i + 4];
                            if (nameLength > data.Length - i - 5)
                                break;
                            points.Add(new AccessPoint(
                                new IPEndPoint(new IPAddress(data.AsSpan(i, 4)), EthernetPort),
                                Encoding.UTF8.GetString(data, i + 5, nameLength)));
                            i += 5 + nameLength;
                        }
                        if (points.Count <= 1)
                            return points.Count == 0 ? (address, "") : (points[0].Endpoint.Address, points[0].Name);

                        foreach (AccessPoint point in points)
                            await socket.SendAsync(DiscoveryPacket(Ping), point.Endpoint, timeout.Token).ConfigureAwait(false);
                        continue;
                    }

                    if (data.Length != 13 || data[4] != Pong)
                        continue;
                    AccessPoint? reply = points.Find(point => point.Endpoint.Equals(packet.RemoteEndPoint));
                    if (reply is null)
                        continue;
                    reply.Ping += unchecked((int)(Environment.TickCount64 - BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(5))));
                    if (++reply.Count >= 5)
                        return SelectAccessPoint(points);
                    await socket.SendAsync(DiscoveryPacket(Ping), reply.Endpoint, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { }
        }

        return points.Count == 0 ? (address, "") : SelectAccessPoint(points);
    }

    private static (IPAddress, string) SelectAccessPoint(List<AccessPoint> points)
    {
        AccessPoint? best = null;
        int bestPing = 1000000;
        foreach (AccessPoint point in points)
        {
            if (point.Count == 0)
            {
                Debug.WriteLine($"{DreamcastNetworkDiagnostics.SelectAccessPointMessage12}{point.Name}{DreamcastNetworkDiagnostics.SelectAccessPointMessage13}{point.Endpoint.Address}{DreamcastNetworkDiagnostics.SelectAccessPointMessage14}");
                continue;
            }
            int ping = point.Ping / point.Count;
            Debug.WriteLine($"{DreamcastNetworkDiagnostics.SelectAccessPointMessage12}{point.Name}{DreamcastNetworkDiagnostics.SelectAccessPointMessage13}{point.Endpoint.Address}{DreamcastNetworkDiagnostics.SelectAccessPointMessage15}{ping}{DreamcastNetworkDiagnostics.SelectAccessPointMessage16}{point.Count}{DreamcastNetworkDiagnostics.SelectAccessPointMessage17}");
            if (ping < bestPing)
            {
                best = point;
                bestPing = ping;
            }
        }
        best ??= points[0];
        return (best.Endpoint.Address, best.Name);
    }

    private static byte[] DiscoveryPacket(byte type)
    {
        byte[] packet = new byte[type == Ping ? 13 : 5];
        BinaryPrimitives.WriteUInt32LittleEndian(packet, DiscoveryMagic);
        packet[4] = type;
        if (type == Ping)
            BinaryPrimitives.WriteInt64LittleEndian(packet.AsSpan(5), Environment.TickCount64);
        return packet;
    }

    private sealed class AccessPoint(IPEndPoint endpoint, string name)
    {
        internal IPEndPoint Endpoint { get; } = endpoint;
        internal string Name { get; } = name;
        internal int Ping { get; set; }
        internal int Count { get; set; }
    }

    private sealed class SendBuffer(bool ethernet, WiresharkCapture capture) : IDisposable
    {
        private readonly object _gate = new();
        private readonly SemaphoreSlim _ready = new(0, 1);
        private readonly byte[] _buffer = new byte[ethernet ? 1600 : 1542];
        private int _pending;
        private bool _disposed;

        internal void Post(ReadOnlySpan<byte> data, bool ethernet)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                int prefix = ethernet ? sizeof(ushort) : 0;
                int available = _buffer.Length - _pending;
                if (data.Length > available - prefix)
                {
                    Debug.WriteLine(ethernet ? DreamcastNetworkDiagnostics.PostMessage18 : DreamcastNetworkDiagnostics.PostMessage19);
                    return;
                }

                bool wasEmpty = _pending == 0;
                if (ethernet)
                {
                    if (data.Length >= 32)
                        capture.Ethernet(data);
                    BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(_pending), (ushort)data.Length);
                    _pending += prefix;
                }
                data.CopyTo(_buffer.AsSpan(_pending));
                _pending += data.Length;
                if (wasEmpty && _pending != 0)
                    _ready.Release();
            }
        }

        internal async Task SendAsync(NetworkStream stream, CancellationToken cancellation)
        {
            while (true)
            {
                await _ready.WaitAsync(cancellation).ConfigureAwait(false);
                bool hasPending;
                do
                {
                    int size;
                    lock (_gate)
                    {
                        size = _pending;
                        if (!ethernet)
                            capture.Ppp(_buffer.AsSpan(0, size), true);
                    }
                    await stream.WriteAsync(_buffer.AsMemory(0, size), cancellation).ConfigureAwait(false);
                    lock (_gate)
                    {
                        _pending -= size;
                        hasPending = _pending != 0;
                        if (hasPending)
                            _buffer.AsSpan(size, _pending).CopyTo(_buffer);
                    }
                }
                while (hasPending);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
                _ready.Dispose();
            }
        }
    }

    private sealed class WiresharkCapture : IDisposable
    {
#if WIRESHARK_DUMP
        private readonly object _gate = new();
        private BinaryWriter? _writer;
        private long _lastPppTimestamp;
#endif

        [Conditional(DreamcastNetworkDiagnostics.PppMessage20)]
        internal void Ppp(ReadOnlySpan<byte> data, bool egress)
        {
#if WIRESHARK_DUMP
            if (data.IsEmpty)
                return;
            lock (_gate)
            {
                try
                {
                    long now = Environment.TickCount64;
                    if (_writer is null)
                    {
                        _writer = new BinaryWriter(File.Open("ppp.dump", FileMode.Append, FileAccess.Write, FileShare.Read));
                        _writer.Write((byte)7);
                        _writer.Write(BinaryPrimitives.ReverseEndianness((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
                        _lastPppTimestamp = now;
                    }
                    uint delta = unchecked((uint)(now / 100 - _lastPppTimestamp / 100));
                    if (delta < 256)
                    {
                        _writer.Write((byte)6);
                        _writer.Write((byte)delta);
                    }
                    else
                    {
                        _writer.Write((byte)5);
                        _writer.Write(BinaryPrimitives.ReverseEndianness(delta));
                    }
                    _lastPppTimestamp = now;
                    _writer.Write(egress ? (byte)1 : (byte)2);
                    _writer.Write(BinaryPrimitives.ReverseEndianness((ushort)data.Length));
                    _writer.Write(data);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(exception.Message);
                }
            }
#endif
        }

        [Conditional(DreamcastNetworkDiagnostics.PppMessage20)]
        internal void Ethernet(ReadOnlySpan<byte> frame)
        {
#if WIRESHARK_DUMP
            lock (_gate)
            {
                try
                {
                    if (_writer is null)
                    {
                        _writer = OpenEthernetCapture();
                        _writer.Write(0x0a0d0d0a);
                        _writer.Write(28);
                        _writer.Write(0x1a2b3c4d);
                        _writer.Write(1);
                        _writer.Write(ulong.MaxValue);
                        _writer.Write(28);
                        _writer.Write(1);
                        _writer.Write(20);
                        _writer.Write(1);
                        _writer.Write(0);
                        _writer.Write(20);
                    }
                    int padding = (4 - frame.Length % 4) % 4;
                    int blockSize = frame.Length + padding + 32;
                    ulong microseconds = (ulong)Environment.TickCount64 * 1000;
                    _writer.Write(6);
                    _writer.Write(blockSize);
                    _writer.Write(0);
                    _writer.Write((uint)(microseconds >> 32));
                    _writer.Write((uint)microseconds);
                    _writer.Write(frame.Length);
                    _writer.Write(frame.Length);
                    _writer.Write(frame);
                    for (int i = 0; i < padding; i++)
                        _writer.Write((byte)0);
                    _writer.Write(blockSize);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(exception.Message);
                }
            }
#endif
        }

#if WIRESHARK_DUMP
        private static BinaryWriter OpenEthernetCapture()
        {
            try
            {
                return new BinaryWriter(File.Create("bba.pcapng"));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                string? home = Environment.GetEnvironmentVariable("HOME");
                if (string.IsNullOrEmpty(home))
                    throw;
                return new BinaryWriter(File.Create(Path.Combine(home, "bba.pcapng")));
            }
        }
#endif

        public void Dispose()
        {
#if WIRESHARK_DUMP
            lock (_gate)
            {
                _writer?.Dispose();
                _writer = null;
            }
#endif
        }
    }
}

