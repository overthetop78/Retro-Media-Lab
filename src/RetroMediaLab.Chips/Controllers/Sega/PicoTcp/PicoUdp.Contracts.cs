using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoUdpHeader
{
    internal const int Size = 8;

    internal PicoTransportAddress Transport;
    internal ushort Length;
    internal ushort Checksum;
}

internal sealed class PicoUdpSocket : PicoSocket
{
    internal const int Unicast = 0x01;
    internal const int Multicast = 0x02;
    internal const int Broadcast = 0xff;

    internal int Mode;
    internal byte MulticastTtl;
}

internal unsafe interface IPicoUdpStack
{
    PicoSocket ResolveSocket(void* socket);
    int ProcessTransportInput(PicoProtocol protocol, PicoFrame* frame);
    int SendNetwork(PicoFrame* frame);
    void StoreNetworkOrigin(void* destination, PicoFrame* frame);
}

internal unsafe delegate int PicoUdpSetSocketOption(PicoSocket socket, int option, void* value);

internal sealed unsafe partial class PicoUdp
{
    internal PicoProtocol Protocol { get; }
    internal partial ushort ChecksumIpv4(PicoFrame* frame);
#if PICO_SUPPORT_IPV6
    internal partial ushort ChecksumIpv6(PicoFrame* frame);
#endif
    internal static partial PicoUdpSocket? Open();
    internal partial ushort Receive(PicoSocket socket, void* buffer, ushort length, void* source, ushort* port, PicoMessageInfo* messageInfo);
}
