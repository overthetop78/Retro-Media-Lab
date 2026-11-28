using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoSocketConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_TCP
internal sealed unsafe partial class PicoSocketTcp
{
    private const int TcpProtocolNumber = 6;
    private const int Ipv4SourceOffset = 12;
    private const int Ipv4DestinationOffset = 16;
    private const int Ipv6SourceOffset = 8;
    private const int Ipv6DestinationOffset = 24;

    private int ValidateOptionArguments(PicoSocket socket, void* value)
    {
        if (value == null)
        {
            _setError(PicoError.Invalid);
            return -1;
        }
        if (socket.Protocol?.Number != TcpProtocolNumber)
        {
            _setError(PicoError.ProtocolNotSupported);
            return -1;
        }
        return 0;
    }

    internal partial int GetOption(PicoSocket socket, int option, void* value)
    {
        if (ValidateOptionArguments(socket, value) < 0)
            return -1;

        switch (option)
        {
            case TcpNoDelay:
                *(int*)value = socket.HasOption(OptionTcpNoDelay) ? 1 : 0;
                return 0;
            case OptionReceiveBuffer:
                return _transport.GetReceiveBufferSize(socket, (uint*)value);
            case OptionSendBuffer:
                return _transport.GetSendBufferSize(socket, (uint*)value);
            default:
                return -1;
        }
    }

    private static void SetNagleOption(PicoSocket socket, void* value)
    {
        if (*(int*)value > 0)
        {
            Debug.WriteLine("setsockopt: Nagle algorithm disabled.");
            socket.EnableOption(OptionTcpNoDelay);
        }
        else
        {
            Debug.WriteLine("setsockopt: Nagle algorithm enabled.");
            socket.DisableOption(OptionTcpNoDelay);
        }
    }

    internal partial int SetOption(PicoSocket socket, int option, void* value)
    {
        if (ValidateOptionArguments(socket, value) < 0)
            return -1;

        switch (option)
        {
            case TcpNoDelay:
                SetNagleOption(socket, value);
                return 0;
            case OptionReceiveBuffer:
                _transport.SetReceiveBufferSize(socket, *(uint*)value);
                return 0;
            case OptionSendBuffer:
                _transport.SetSendBufferSize(socket, *(uint*)value);
                return 0;
            case OptionKeepCount:
                _transport.SetKeepAliveProbes(socket, *(uint*)value);
                return 0;
            case OptionKeepIdle:
                _transport.SetKeepAliveTime(socket, *(uint*)value);
                return 0;
            case OptionKeepInterval:
                _transport.SetKeepAliveInterval(socket, *(uint*)value);
                return 0;
            case OptionLinger:
                _transport.SetLinger(socket, *(uint*)value);
                return 0;
            default:
                _setError(PicoError.Invalid);
                return -1;
        }
    }

    internal partial void Cleanup(PicoSocket socket)
    {
        if (socket.IsTcp(_transport.Protocol))
            _transport.CleanupQueues(socket);
    }

    internal static partial void Delete(PicoSocket socket)
    {
        if (socket.Parent is { } parent)
            parent.PendingConnections--;
    }

    private static PicoSocket? DeliverIpv4(PicoSocket socket, PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4
        ushort sourcePort = ((PicoTransportAddress*)frame->TransportHeader)->SourcePort;
        uint local = socket.LocalAddress.Ipv4.Address;
        uint remote = socket.RemoteAddress.Ipv4.Address;
        uint source = Unsafe.ReadUnaligned<uint>(frame->NetworkHeader + Ipv4SourceOffset);
        uint destination = Unsafe.ReadUnaligned<uint>(frame->NetworkHeader + Ipv4DestinationOffset);
        if (socket.RemotePort == sourcePort && remote == source && (local == 0 || local == destination))
            return socket;
        if (socket.RemotePort == 0 && (local == 0 || local == destination))
            return socket;
#endif
        return null;
    }

    private static PicoSocket? DeliverIpv6(PicoSocket socket, PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV6
        ushort sourcePort = ((PicoTransportAddress*)frame->TransportHeader)->SourcePort;
        PicoIp6 local = socket.LocalAddress.Ipv6;
        PicoIp6 remote = socket.RemoteAddress.Ipv6;
        PicoIp6 source = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + Ipv6SourceOffset);
        PicoIp6 destination = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + Ipv6DestinationOffset);
        PicoIp6 any = default;
        const int size = PicoConstants.Ipv6Size;
        var localAddress = new ReadOnlySpan<byte>(local.Address, size);
        bool matchesLocal = localAddress.SequenceEqual(new ReadOnlySpan<byte>(any.Address, size))
            || localAddress.SequenceEqual(new ReadOnlySpan<byte>(destination.Address, size));
        if (socket.RemotePort == sourcePort
            && new ReadOnlySpan<byte>(remote.Address, size).SequenceEqual(new ReadOnlySpan<byte>(source.Address, size))
            && matchesLocal)
            return socket;
        if (socket.RemotePort == 0 && matchesLocal)
            return socket;
#endif
        return null;
    }

    private int DeliverTo(PicoSocket? socket, PicoFrame* frame)
    {
        if (socket is null)
            return -1;

        _transport.Input(socket, frame);
        if (socket.PendingEvents != 0 && socket.Wakeup is { } wakeup)
        {
            wakeup(socket.PendingEvents, socket);
            if (socket.Parent is null)
                socket.PendingEvents = 0;
        }
        return 0;
    }

    internal partial int Deliver(PicoSocketPort port, PicoFrame* frame)
    {
        PicoSocket? found = null;
        PicoSocket? target = null;
        foreach (PicoTreeNode node in port.Sockets.TraverseSafe())
        {
            var socket = (PicoSocket)node.Key!;
            if (PicoProtocol.IsIpv4(frame))
                found = DeliverIpv4(socket, frame);
            if (PicoProtocol.IsIpv6(frame))
                found = DeliverIpv6(socket, frame);

            if (found is not null)
            {
                target = found;
                if (found.RemotePort != 0)
                    break;
            }
        }
        return DeliverTo(target, frame);
    }

    internal partial PicoSocket? Open(ushort family)
    {
        PicoSocket? socket = _transport.Open(family);
        if (socket is null)
        {
            _setError(PicoError.OutOfMemory);
            return null;
        }
        socket.Protocol = _transport.Protocol;
        return socket;
    }

    internal partial int Read(PicoSocket socket, void* buffer, uint length)
    {
        if ((socket.State & StateShutRemote) != 0 && _transport.IsReceiveQueueEmpty(socket))
        {
            _setError(PicoError.Shutdown);
            return -1;
        }
        return _transport.Read(socket, buffer, length);
    }

    internal partial void UpdateFlags(PicoFrame* frame, PicoSocket socket)
    {
        if (socket.IsTcp(_transport.Protocol))
            _transport.UpdateFlags(frame, socket);
    }
}
#endif
