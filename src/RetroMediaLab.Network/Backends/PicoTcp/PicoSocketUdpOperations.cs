using static RetroMediaLab.Network.Backends.PicoTcp.PicoSocketConstants;

namespace RetroMediaLab.Network.Backends.PicoTcp;

#if PICO_SUPPORT_MCAST
internal unsafe interface IPicoSocketMulticastOperations
{
#if PICO_SUPPORT_IPV4
    int FilterIpv4(PicoSocket socket, PicoIp4* destination, PicoIp4* source);
    void* FindIpv4LinkDevice(PicoIp4* address);
#endif
#if PICO_SUPPORT_IPV6
    bool HasIpv6Link(PicoIp6* address);
    void* FindIpv6LinkDevice(PicoIp6* address);
#endif
    int SetOption(PicoSocket socket, int option, void* value);
    int GetOption(PicoSocket socket, int option, void* value);
}
#endif

internal sealed unsafe class PicoSocketUdpOperations(
    Action<PicoError> setError,
    IPicoStackLayers stack
#if PICO_SUPPORT_MCAST
    , IPicoSocketMulticastOperations multicast
#endif
    ) : IPicoSocketUdpProtocol
{
#if PICO_SUPPORT_IPV6
    private const int Ipv6SourceOffset = 8;
    private const int Ipv6DestinationOffset = 24;
#endif

    public PicoSocket? Open()
    {
#if PICO_SUPPORT_UDP
        PicoSocket? socket = PicoUdp.Open();
        if (socket is null)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }

        socket.Protocol = stack.GetTransport(PicoAddressing.ProtocolUdp);
        socket.Input.Overhead = (ushort)sizeof(PicoFrame);
        socket.Output.Overhead = (ushort)sizeof(PicoFrame);
        return socket;
#else
        return null;
#endif
    }

#if PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6
    private static int EnqueueAndWakeup(PicoQueue queue, PicoSocket socket, PicoFrame* copy)
    {
        if (queue.Enqueue(copy) > 0)
        {
            socket.Wakeup?.Invoke(EventRead, socket);
        }
        else
        {
            PicoFrameOperations.Discard(copy);
            return -1;
        }

        return 0;
    }
#endif

#if PICO_SUPPORT_IPV4
#if PICO_SUPPORT_MCAST
    private int CheckIpv4Multicast(PicoSocket socket, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (stack.IsIpv4Multicast(header->Destination.Address)
            && multicast.FilterIpv4(socket, &header->Destination, &header->Source) < 0)
            return -1;

        if (stack.FindIpv4Link(header->Source) && !socket.HasOption(OptionMulticastLoop))
            return -1;

        return 0;
    }

    private int DeliverIpv4Multicast(PicoSocket socket, PicoFrame* frame)
    {
        PicoIp4 local = socket.LocalAddress.Ipv4;
        void* device = multicast.FindIpv4LinkDevice(&local);
        if (CheckIpv4Multicast(socket, frame) < 0)
            return 0;

        if (local.Address == PicoIpv4Constants.Any || device == frame->Device)
        {
            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
                return -1;

            EnqueueAndWakeup(socket.Input, socket, copy);
        }

        return 0;
    }
#endif

    private static int DeliverIpv4Unicast(PicoSocket socket, PicoFrame* frame)
    {
        PicoFrame* copy = PicoFrameOperations.Copy(frame);
        if (copy == null)
            return -1;

        EnqueueAndWakeup(socket.Input, socket, copy);
        return 0;
    }

    private int DeliverIpv4(PicoSocket socket, PicoFrame* frame, bool discardOnFailure)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        uint local = socket.LocalAddress.Ipv4.Address;
        uint destination = header->Destination.Address;
        int result = 0;
        if (stack.IsIpv4Broadcast(destination) || stack.IsIpv4Multicast(destination))
        {
#if PICO_SUPPORT_MCAST
            result = DeliverIpv4Multicast(socket, frame);
#endif
        }
        else if (local == PicoIpv4Constants.Any || local == destination)
        {
            result = DeliverIpv4Unicast(socket, frame);
        }

        if (result == 0 || discardOnFailure)
            PicoFrameOperations.Discard(frame);
        return result;
    }
#endif

#if PICO_SUPPORT_IPV6
#if PICO_SUPPORT_MCAST
    private int DeliverIpv6Multicast(PicoSocket socket, PicoFrame* frame)
    {
        PicoIp6 local = socket.LocalAddress.Ipv6;
        void* device = multicast.FindIpv6LinkDevice(&local);
        var source = (PicoIp6*)(frame->NetworkHeader + Ipv6SourceOffset);
        if (multicast.HasIpv6Link(source) && !socket.HasOption(OptionMulticastLoop))
            return 0;

        if (stack.IsIpv6Unspecified(local.Address) || device == frame->Device)
        {
            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
                return -1;

            EnqueueAndWakeup(socket.Input, socket, copy);
        }

        return 0;
    }
#endif

    private int DeliverIpv6(PicoSocket socket, PicoFrame* frame, bool discardOnFailure)
    {
        PicoIp6 local = socket.LocalAddress.Ipv6;
        PicoIp6 destination = *(PicoIp6*)(frame->NetworkHeader + Ipv6DestinationOffset);
        if (stack.IsIpv6Multicast(destination.Address))
        {
#if PICO_SUPPORT_MCAST
            int result = DeliverIpv6Multicast(socket, frame);
            if (result == 0 || discardOnFailure)
                PicoFrameOperations.Discard(frame);
            return result;
#endif
        }
        else if (stack.IsIpv6Unspecified(local.Address) || stack.CompareIpv6(&local, &destination) == 0)
        {
            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
            {
                if (discardOnFailure)
                    PicoFrameOperations.Discard(frame);
                return -1;
            }

            EnqueueAndWakeup(socket.Input, socket, copy);
        }

        PicoFrameOperations.Discard(frame);
        return 0;
    }
#endif

    public int Deliver(PicoSocketPort port, PicoFrame* frame, bool discardOnFailure = true)
    {
        setError(PicoError.ProtocolNotSupported);
#if PICO_SUPPORT_UDP
        PicoSocket? socket = null;
        setError(PicoError.NoError);
        foreach (PicoTreeNode node in port.Sockets.TraverseSafe())
        {
            socket = (PicoSocket)node.Key!;
            if (PicoProtocol.IsIpv4(frame))
            {
#if PICO_SUPPORT_IPV4
                return DeliverIpv4(socket, frame, discardOnFailure);
#endif
            }
            else if (PicoProtocol.IsIpv6(frame))
            {
#if PICO_SUPPORT_IPV6
                return DeliverIpv6(socket, frame, discardOnFailure);
#endif
            }
        }

        if (socket is not null || discardOnFailure)
            PicoFrameOperations.Discard(frame);
        if (socket is not null)
            return 0;

        setError(PicoError.NoDeviceOrAddress);
#endif
        return -1;
    }

#if PICO_SUPPORT_UDP
    public int SetOption(PicoSocket socket, int option, void* value)
    {
        switch (option)
        {
            case OptionReceiveBuffer:
                socket.Input.MaxSize = *(uint*)value;
                return 0;
            case OptionSendBuffer:
                socket.Output.MaxSize = *(uint*)value;
                return 0;
        }

#if PICO_SUPPORT_MCAST
        return multicast.SetOption(socket, option, value);
#else
        setError(PicoError.Invalid);
        return -1;
#endif
    }

    public int GetOption(PicoSocket socket, int option, void* value)
    {
        var result = (uint*)value;
        switch (option)
        {
            case OptionReceiveBuffer:
                *result = socket.Input.MaxSize;
                return 0;
            case OptionSendBuffer:
                *result = socket.Output.MaxSize;
                return 0;
        }

#if PICO_SUPPORT_MCAST
        return multicast.GetOption(socket, option, value);
#else
        setError(PicoError.Invalid);
        return -1;
#endif
    }
#endif
}
