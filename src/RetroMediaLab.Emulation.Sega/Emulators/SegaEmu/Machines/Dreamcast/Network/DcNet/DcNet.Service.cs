using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Network.DcNet;

internal sealed partial class DcNetService(Action<bool> setNetworkState, Func<string> readGameId, DreamcastNetwork network, string server = "", IPAddress? localAddress = null) : INetworkSession
{
    private readonly Channel<byte> _toModem = Channel.CreateBounded<byte>(new BoundedChannelOptions(MaxPppFrameSize)
    {
        SingleReader = true,
        SingleWriter = true,
        FullMode = BoundedChannelFullMode.Wait,
    });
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
        {
            if (!_worker.IsCompleted)
                return;

            try
            {
                _worker.GetAwaiter().GetResult();
            }
            finally
            {
                _worker = null;
                _cancellation!.Dispose();
                _cancellation = null;
            }
        }

        bool ethernet = network.BroadbandAdapterEnabled;
        bool powerSmash = readGameId() is PowerSmashProductId0 or PowerSmashProductId1 or PowerSmashProductId2 or PowerSmashProductId3;
        while (_toModem.Reader.TryRead(out _)) { }
        var cancellation = new CancellationTokenSource();
        bool started = false;
        try
        {
            _worker = Task.Run(() => RunAsync(ethernet, powerSmash, cancellation.Token));
            _cancellation = cancellation;
            started = true;
        }
        finally
        {
            if (!started)
                cancellation.Dispose();
        }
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
                    Sh4HostNotifications.Notify(DreamcastNetworkDiagnostics.Disconnected, 3000);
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

    public void WriteModem(byte value) => Volatile.Read(ref _pppSocket)?.Post([value]);

    public int ReadModem() => _toModem.Reader.TryRead(out byte value) ? value : -1;

    public int ModemAvailable() => _toModem.Reader.Count;

    public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        if (IsDhcpRelease(frame))
        {
            Stop();
            return;
        }

        SendBuffer? socket = Volatile.Read(ref _ethernetSocket);
        if (socket is null)
            StartThread();
        else
            socket.Post(frame);
    }

    private static bool IsDhcpRelease(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < EthernetHeaderSize + MinimumIpv4HeaderSize
            || BinaryPrimitives.ReadUInt16BigEndian(frame[(EthernetHeaderSize - sizeof(ushort))..]) != EthernetIpv4Type)
            return false;
        ReadOnlySpan<byte> ip = frame[EthernetHeaderSize..];
        int headerLength = (ip[0] & Ipv4HeaderLengthMask) * Ipv4HeaderLengthUnit;
        int packetLength = BinaryPrimitives.ReadUInt16BigEndian(ip[Ipv4LengthOffset..]);
        if ((ip[0] >> Ipv4VersionShift) != Ipv4Version || headerLength < MinimumIpv4HeaderSize || packetLength > ip.Length
            || packetLength < headerLength + UdpHeaderSize || ip[Ipv4ProtocolOffset] != UdpProtocol
            || (BinaryPrimitives.ReadUInt16BigEndian(ip[Ipv4FragmentOffset..]) & Ipv4FragmentMask) != 0)
            return false;
        ReadOnlySpan<byte> udp = ip.Slice(headerLength, packetLength - headerLength);
        int length = BinaryPrimitives.ReadUInt16BigEndian(udp[UdpLengthOffset..]);
        if (BinaryPrimitives.ReadUInt16BigEndian(udp) != DhcpClientPort
            || BinaryPrimitives.ReadUInt16BigEndian(udp[sizeof(ushort)..]) != DhcpServerPort
            || length < UdpHeaderSize + DhcpHeaderSize || length > udp.Length
            || BinaryPrimitives.ReadUInt32BigEndian(udp[(UdpHeaderSize + DhcpCookieOffset)..]) != DhcpCookie)
            return false;
        ReadOnlySpan<byte> options = udp.Slice(UdpHeaderSize + DhcpHeaderSize, length - UdpHeaderSize - DhcpHeaderSize);
        for (int offset = 0; offset < options.Length;)
        {
            byte option = options[offset++];
            if (option == DhcpEndOption)
                break;
            if (option == DhcpPaddingOption)
                continue;
            if (offset >= options.Length)
                break;
            int optionLength = options[offset++];
            if (optionLength > options.Length - offset)
                break;
            if (option == DhcpMessageTypeOption && optionLength == sizeof(byte) && options[offset] == DhcpReleaseMessage)
                return true;
            offset += optionLength;
        }
        return false;
    }

    private async Task RunAsync(bool ethernet, bool powerSmash, CancellationToken cancellation)
    {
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
                    Debug.WriteLine(DreamcastNetworkDiagnostics.DiscoveryFailed(exception.Message));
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
                string message = ethernet ? DreamcastNetworkDiagnostics.ConnectedEthernet : DreamcastNetworkDiagnostics.ConnectedModem;
                Sh4HostNotifications.Notify(message, 5000, name);
                NetworkStream stream = client.GetStream();
                using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                using var capture = new WiresharkCapture();
                using var sendBuffer = new SendBuffer(ethernet, capture);
                if (ethernet)
                {
                    sendBuffer.Post(EthernetHandshake);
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
                bool firstFailed = true;
                try
                {
                    await stopped.ConfigureAwait(false);
                    firstFailed = false;
                }
                finally
                {
                    connection.Cancel();
                    try
                    {
                        await (stopped == receive ? send : receive).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (connection.IsCancellationRequested) { }
                    catch (Exception exception) when (firstFailed)
                    {
                        Trace.TraceWarning(DreamcastNetworkDiagnostics.SocketError(exception.Message));
                    }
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
            Debug.WriteLine(DreamcastNetworkDiagnostics.ConnectionError(exception.Message));
            Sh4HostNotifications.Notify(DreamcastNetworkDiagnostics.ConnectionFailed, 8000, exception.Message);
        }
        catch (IOException exception)
        {
            Trace.TraceWarning(DreamcastNetworkDiagnostics.SocketError(exception.Message));
        }
    }

    private async Task ReceivePppAsync(NetworkStream stream, bool powerSmash, WiresharkCapture capture, CancellationToken cancellation)
    {
        byte[] buffer = new byte[MaxPppFrameSize];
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
                    await _toModem.Writer.WriteAsync(buffer[i], cancellation).ConfigureAwait(false);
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
                    await _toModem.Writer.WriteAsync((byte)'~', cancellation).ConfigureAwait(false);
                for (int i = 0; i <= flag; i++)
                    await _toModem.Writer.WriteAsync(buffer[i], cancellation).ConfigureAwait(false);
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
                Trace.TraceWarning(DreamcastNetworkDiagnostics.InvalidFrameSize(frameLength));
                return;
            }
            await stream.ReadExactlyAsync(frame.AsMemory(0, frameLength), cancellation).ConfigureAwait(false);
            capture.Ethernet(frame.AsSpan(0, frameLength));
            network.ReceiveBroadbandFrame(frame.AsSpan(0, frameLength));
        }
    }

}
