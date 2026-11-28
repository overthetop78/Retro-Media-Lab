using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoUdp
{
    private const byte ProtocolNumber = 17;
    private const int Ipv4SourceOffset = 12;
    private const int Ipv4DestinationOffset = 16;
    private const int Ipv6SourceOffset = 8;
    private const int Ipv6DestinationOffset = 24;
    private static readonly int FrameOverhead = sizeof(PicoFrame);
    private static readonly PicoQueue Input = new();
    private static readonly PicoQueue Output = new();
    internal static readonly PicoProtocol Protocol = CreateProtocol();

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Ipv4PseudoHeader
    {
        internal PicoIp4 Source;
        internal PicoIp4 Destination;
        internal byte Zero;
        internal byte Protocol;
        internal ushort Length;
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

    private static IPicoUdpStack? _protocolStack;
    private readonly IPicoUdpStack _stack;

    internal PicoUdp(IPicoUdpStack stack) => _stack = stack;

    internal PicoProtocol BindProtocol()
    {
        _protocolStack = _stack;
        return Protocol;
    }

    internal void UnbindProtocol()
    {
        if (ReferenceEquals(_protocolStack, _stack))
            _protocolStack = null;
    }

    private static PicoProtocol CreateProtocol()
    {
        var protocol = new PicoProtocol
        {
            Number = ProtocolNumber,
            Layer = PicoProtocolLayer.Transport,
            ProcessInput = static (self, frame) => _protocolStack!.ProcessTransportInput(self, frame),
            ProcessOutput = ProcessOutput,
            Push = Push,
            Input = Input,
            Output = Output,
        };
        "udp"u8.CopyTo(protocol.Name);
        return protocol;
    }

    internal partial ushort ChecksumIpv4(PicoFrame* frame)
    {
        Ipv4PseudoHeader pseudo;
        if (frame->Socket != null)
        {
            Log("UDP CRC: on outgoing frame");
            PicoSocket socket = _stack.ResolveSocket(frame->Socket);
            pseudo.Source = socket.LocalAddress.Ipv4;
            pseudo.Destination = socket.RemoteAddress.Ipv4;
        }
        else
        {
            Log("UDP CRC: on incomming frame");
            pseudo.Source = Unsafe.ReadUnaligned<PicoIp4>(frame->NetworkHeader + Ipv4SourceOffset);
            pseudo.Destination = Unsafe.ReadUnaligned<PicoIp4>(frame->NetworkHeader + Ipv4DestinationOffset);
        }

        pseudo.Zero = 0;
        pseudo.Protocol = ProtocolNumber;
        pseudo.Length = NetworkOrder(frame->TransportLength);
        return PicoFrameOperations.DualBufferChecksum(&pseudo, (uint)sizeof(Ipv4PseudoHeader), frame->TransportHeader, frame->TransportLength);
    }

#if PICO_SUPPORT_IPV6
    internal partial ushort ChecksumIpv6(PicoFrame* frame)
    {
        Ipv6PseudoHeader pseudo = default;
        var endpoint = (PicoRemoteEndpoint*)frame->Info;

        if (frame->Socket != null)
        {
            PicoSocket socket = _stack.ResolveSocket(frame->Socket);
            pseudo.Source = socket.LocalAddress.Ipv6;
            pseudo.Destination = endpoint != null ? endpoint->Address.Ipv6 : socket.RemoteAddress.Ipv6;
        }
        else
        {
            pseudo.Source = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + Ipv6SourceOffset);
            pseudo.Destination = Unsafe.ReadUnaligned<PicoIp6>(frame->NetworkHeader + Ipv6DestinationOffset);
        }

        uint length = frame->TransportLength;
        pseudo.Length = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(length) : length;
        pseudo.NextHeader = ProtocolNumber;
        return PicoFrameOperations.DualBufferChecksum(&pseudo, (uint)sizeof(Ipv6PseudoHeader), frame->TransportHeader, frame->TransportLength);
    }
#endif

    private static int ProcessOutput(PicoProtocol self, PicoFrame* frame) => _protocolStack!.SendNetwork(frame);

    private static int Push(PicoProtocol self, PicoFrame* frame)
    {
        var header = (PicoUdpHeader*)frame->TransportHeader;
        var endpoint = (PicoRemoteEndpoint*)frame->Info;

        if (frame->TransportHeader != frame->Payload)
        {
            header->Transport.SourcePort = frame->LocalPort != 0
                ? frame->LocalPort
                : _protocolStack!.ResolveSocket(frame->Socket).LocalPort;
            header->Transport.DestinationPort = endpoint != null
                ? endpoint->Port
                : _protocolStack!.ResolveSocket(frame->Socket).RemotePort;
            header->Length = NetworkOrder(frame->TransportLength);
            header->Checksum = 0;
        }

        return self.Output.Enqueue(frame) > 0 ? frame->PayloadLength : 0;
    }

    internal static partial PicoUdpSocket? Open()
    {
        PicoUdpSocket socket;
        try
        {
            socket = new PicoUdpSocket();
        }
        catch (OutOfMemoryException)
        {
            return null;
        }

        socket.Mode = PicoUdpSocket.Unicast;
#if PICO_SUPPORT_MCAST
        socket.MulticastTtl = PicoSocketConstants.DefaultMulticastTtl;
        socket.EnableOption(PicoSocketConstants.OptionMulticastLoop);
#endif
        return socket;
    }

    private static void GetMessageInfo(PicoFrame* frame, PicoMessageInfo* messageInfo)
    {
        if (messageInfo == null || frame->NetworkHeader == null)
            return;

        messageInfo->Device = frame->Device;
        if (PicoProtocol.IsIpv4(frame))
        {
#if PICO_SUPPORT_IPV4
            messageInfo->Ttl = frame->NetworkHeader[8];
            messageInfo->Tos = frame->NetworkHeader[1];
            messageInfo->LocalAddress.Ipv4 = Unsafe.ReadUnaligned<PicoIp4>(frame->NetworkHeader + Ipv4DestinationOffset);
            messageInfo->LocalPort = ((PicoUdpHeader*)frame->TransportHeader)->Transport.DestinationPort;
#endif
        }
        else
        {
#if PICO_SUPPORT_IPV6
            messageInfo->Ttl = frame->NetworkHeader[7];
            messageInfo->Tos = (byte)((Unsafe.ReadUnaligned<uint>(frame->NetworkHeader) >> 20) & 0xff);
#endif
        }
    }

    internal partial ushort Receive(PicoSocket socket, void* buffer, ushort length, void* source, ushort* port, PicoMessageInfo* messageInfo)
    {
        PicoFrame* frame = socket.Input.Peek();
        if (frame == null)
            return 0;

        if (frame->PayloadLength == 0)
        {
            frame->Payload = frame->TransportHeader + sizeof(PicoUdpHeader);
            frame->PayloadLength = unchecked((ushort)(frame->TransportLength - sizeof(PicoUdpHeader)));
        }

        Log($"expected: {length}, got: {frame->PayloadLength}");
        if (source != null)
            _stack.StoreNetworkOrigin(source, frame);
        if (port != null)
            *port = ((PicoUdpHeader*)frame->TransportHeader)->Transport.SourcePort;
        if (messageInfo != null)
            GetMessageInfo(frame, messageInfo);

        if (frame->PayloadLength > length)
        {
            NativeMemory.Copy(frame->Payload, buffer, length);
            frame->Payload += length;
            frame->PayloadLength -= length;
            return length;
        }

        ushort result = frame->PayloadLength;
        NativeMemory.Copy(frame->Payload, buffer, frame->PayloadLength);
        frame = socket.Input.Dequeue();
        PicoFrameOperations.Discard(frame);
        return result;
    }

    private static ushort NetworkOrder(ushort value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    [Conditional("DEBUG_UDP")]
    private static void Log(string message) => Trace.WriteLine(message);
}
