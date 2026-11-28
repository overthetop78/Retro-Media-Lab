using System.Buffers.Binary;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_ETH
internal sealed unsafe partial class PicoEthernet
{
    private static ReadOnlySpan<byte> Multicast => [0x01, 0x00, 0x5e, 0x00, 0x00, 0x00];
#if PICO_SUPPORT_IPV6
    private static ReadOnlySpan<byte> Multicast6 => [0x33, 0x33, 0x00, 0x00, 0x00, 0x00];
#endif

    private const int Ipv4DestinationOffset = 16;
    private const int Ipv6DestinationOffset = 24;
    private const ushort Ipv4Type = 0x0800;
    private const ushort Ipv6Type = 0x86dd;
    private const ushort ArpType = 0x0806;
    private readonly IPicoEthernetStack _stack;

    internal PicoEthernet(IPicoEthernetStack stack)
    {
        _stack = stack;
        Protocol = new PicoProtocol
        {
            Layer = PicoProtocolLayer.Datalink,
            Allocate = Allocate,
            ProcessInput = ProcessInput,
            ProcessOutput = ProcessOutput,
            Input = new PicoQueue(),
            Output = new PicoQueue(),
        };
        "ethernet"u8.CopyTo(Protocol.Name);
    }

    private int ProcessOutput(PicoProtocol self, PicoFrame* frame) => Send(frame);
    private int ProcessInput(PicoProtocol self, PicoFrame* frame) => Receive(frame) <= 0 ? 1 : 0;

    private PicoFrame* Allocate(PicoProtocol self, void* device, ushort size)
    {
        uint overhead = device == null ? 0 : _stack.DeviceOverhead(device);
        PicoFrame* frame = PicoFrameOperations.Allocate(overhead + size + PicoEthernetHeader.Size);
        if (frame == null)
            return null;

        frame->Device = device;
        frame->DatalinkHeader = frame->Buffer + overhead;
        frame->NetworkHeader = frame->DatalinkHeader + PicoEthernetHeader.Size;
        return frame;
    }

    private static uint Ipv4Destination(PicoFrame* frame) =>
        System.Runtime.CompilerServices.Unsafe.ReadUnaligned<uint>(frame->NetworkHeader + Ipv4DestinationOffset);

    private bool DestinationIsBroadcast(PicoFrame* frame)
    {
        if (frame == null || PicoProtocol.IsIpv6(frame))
            return false;

#if PICO_SUPPORT_IPV4
        return _stack.IsIpv4Broadcast(Ipv4Destination(frame));
#else
        return false;
#endif
    }

    private bool DestinationIsMulticast(PicoFrame* frame)
    {
        if (frame == null)
            return false;

#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
            return _stack.IsIpv6Multicast(frame->NetworkHeader + Ipv6DestinationOffset);
#endif
#if PICO_SUPPORT_IPV4
        return _stack.IsIpv4Multicast(Ipv4Destination(frame));
#else
        return false;
#endif
    }

#if PICO_SUPPORT_IPV4
    private int Ipv4Receive(PicoFrame* frame)
    {
        if (PicoProtocol.IsIpv4(frame))
        {
            if (_stack.Ipv4.Input.Enqueue(frame) < 0)
            {
                PicoFrameOperations.Discard(frame);
                return -1;
            }
        }
        else
        {
            _stack.Icmp4ParameterProblem(frame, 0);
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        return unchecked((int)frame->BufferLength);
    }
#endif

#if PICO_SUPPORT_IPV6
    private int Ipv6Receive(PicoFrame* frame)
    {
        if (PicoProtocol.IsIpv6(frame))
        {
            if (_stack.Ipv6.Input.Enqueue(frame) < 0)
            {
                PicoFrameOperations.Discard(frame);
                return -1;
            }
        }
        else
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        return unchecked((int)frame->BufferLength);
    }
#endif

    private int ReceiveByType(PicoFrame* frame)
    {
        var header = (PicoEthernetHeader*)frame->DatalinkHeader;
        frame->NetworkHeader = frame->DatalinkHeader + PicoEthernetHeader.Size;

        ushort protocol = ToNetworkOrder(header->Protocol);
#if PICO_SUPPORT_IPV4
        if (protocol == ArpType)
            return _stack.ArpReceive(frame);
        if (protocol == Ipv4Type)
            return Ipv4Receive(frame);
#endif
#if PICO_SUPPORT_IPV6
        if (protocol == Ipv6Type)
            return Ipv6Receive(frame);
#endif

        PicoFrameOperations.Discard(frame);
        return -1;
    }

    private static void CheckBroadcast(PicoFrame* frame)
    {
        var header = (PicoEthernetHeader*)frame->DatalinkHeader;
        if (Mac(header->Destination).SequenceEqual(PicoAddressing.EthernetAll))
            frame->Flags |= PicoFrame.Broadcast;
    }

    private int Receive(PicoFrame* frame)
    {
        if (frame == null || frame->Device == null || frame->DatalinkHeader == null)
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        var header = (PicoEthernetHeader*)frame->DatalinkHeader;
        ReadOnlySpan<byte> destination = Mac(header->Destination);
        if (!destination.SequenceEqual(Mac(_stack.DeviceMac(frame->Device)->Address)) &&
            !destination[..3].SequenceEqual(Multicast[..3]) &&
#if PICO_SUPPORT_IPV6
            !destination[..2].SequenceEqual(Multicast6[..2]) &&
#endif
            !destination.SequenceEqual(PicoAddressing.EthernetAll))
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        CheckBroadcast(frame);
        return ReceiveByType(frame);
    }

    private static void TranslateMulticast(PicoFrame* frame, Span<byte> address)
    {
        uint destination = Ipv4Destination(frame);
        if (BitConverter.IsLittleEndian)
            destination = BinaryPrimitives.ReverseEndianness(destination);

        address[5] = (byte)(destination & 0xff);
        address[4] = (byte)((destination & 0xff00) >> 8);
        address[3] = (byte)((destination & 0x7f0000) >> 16);
    }

#if PICO_SUPPORT_IPV6
    private static void TranslateMulticast6(PicoFrame* frame, Span<byte> address)
    {
        byte* destination = frame->NetworkHeader + Ipv6DestinationOffset;
        address[5] = destination[PicoConstants.Ipv6Size - 1];
        address[4] = destination[PicoConstants.Ipv6Size - 2];
        address[3] = destination[PicoConstants.Ipv6Size - 3];
        address[2] = destination[PicoConstants.Ipv6Size - 4];
    }
#endif

    private int Ipv6Destination(PicoFrame* frame, PicoEth* destination)
    {
        int result = -1;
        if (destination == null)
            return -1;

#if PICO_SUPPORT_IPV6
        if (DestinationIsMulticast(frame))
        {
            Span<byte> multicast = stackalloc byte[PicoConstants.EthernetSize];
            Multicast6.CopyTo(multicast);
            TranslateMulticast6(frame, multicast);
            multicast.CopyTo(Mac(destination->Address));
            result = 0;
        }
        else
        {
            PicoEth* neighbor = _stack.Ipv6GetNeighbor(frame);
            if (neighbor != null)
            {
                Mac(neighbor->Address).CopyTo(Mac(destination->Address));
                result = 0;
            }
        }
#else
        _stack.SetError(PicoError.ProtocolNotSupported);
#endif
        return result;
    }

    private bool SendLocal(PicoFrame* frame, PicoEthernetHeader* header)
    {
        if (header == null)
            return false;

        if (Mac(header->Destination).SequenceEqual(Mac(header->Source)))
        {
            PicoFrame* clone = PicoFrameOperations.Copy(frame);
            Debug.WriteLine("sending out packet destined for our own mac");
            if (Receive(clone) < 0)
            {
                Debug.WriteLine("pico_ethernet_receive() failed");
                return false;
            }
            PicoFrameOperations.Discard(frame);
            return true;
        }

        return false;
    }

    private bool Dispatch(PicoFrame* frame) => _stack.SendToDevice(frame) > 0;

    private static int CheckHeadroom(PicoFrame* frame)
    {
        uint headroom = unchecked((uint)(frame->NetworkHeader - frame->Buffer));
        if (headroom < PicoEthernetHeader.Size)
        {
            uint grow = PicoEthernetHeader.Size - headroom;
            return PicoFrameOperations.GrowHead(frame, unchecked(frame->BufferLength + grow));
        }

        return 0;
    }

    internal int Send(PicoFrame* frame)
    {
        PicoEth destination = default;
        bool destinationValid = false;
        ushort protocol = Ipv4Type;

#if PICO_SUPPORT_IPV6
        if (PicoProtocol.IsIpv6(frame))
        {
            if (Ipv6Destination(frame, &destination) < 0)
            {
                int length = unchecked((int)frame->Length);
                _stack.Ipv6Postpone(frame);
                return length;
            }

            destinationValid = true;
            protocol = Ipv6Type;
        }
        else
#endif
        if (frame->IsBroadcast || DestinationIsBroadcast(frame))
        {
            PicoAddressing.EthernetAll.CopyTo(Mac(destination.Address));
            destinationValid = true;
        }
        else if (DestinationIsMulticast(frame))
        {
            Span<byte> multicast = stackalloc byte[PicoConstants.EthernetSize];
            Multicast.CopyTo(multicast);
            TranslateMulticast(frame, multicast);
            multicast.CopyTo(Mac(destination.Address));
            destinationValid = true;
        }
#if PICO_SUPPORT_IPV4
        else
        {
            PicoEth* arp = _stack.ArpGet(frame);
            if (arp != null)
            {
                Mac(arp->Address).CopyTo(Mac(destination.Address));
                destinationValid = true;
            }
            else
            {
                int length = unchecked((int)frame->Length);
                _stack.ArpPostpone(frame);
                return length;
            }
        }
#endif

        if (destinationValid && CheckHeadroom(frame) == 0)
        {
            var header = (PicoEthernetHeader*)frame->DatalinkHeader;
            if (frame->Start > frame->Buffer && frame->Start - frame->Buffer >= PicoEthernetHeader.Size)
            {
                frame->Start -= PicoEthernetHeader.Size;
                frame->Length += PicoEthernetHeader.Size;
                frame->DatalinkHeader = frame->Start;
                header = (PicoEthernetHeader*)frame->DatalinkHeader;
                Mac(_stack.DeviceMac(frame->Device)->Address).CopyTo(Mac(header->Source));
                Mac(destination.Address).CopyTo(Mac(header->Destination));
                header->Protocol = ToNetworkOrder(protocol);
            }

            int length = unchecked((int)frame->Length);
            if (SendLocal(frame, header))
                return length;
            if (Ipv4Destination(frame) == PicoConstants.Ipv4Broadcast)
                return _stack.DeviceBroadcast(frame) > 0 ? length : 0;
            if (Dispatch(frame))
                return length;
        }

        PicoFrameOperations.Discard(frame);
        return 0;
    }

    private static Span<byte> Mac(byte* address) => new(address, PicoConstants.EthernetSize);

    private static ushort ToNetworkOrder(ushort value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;
}
#endif
