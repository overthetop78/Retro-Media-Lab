using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;
[StructLayout(LayoutKind.Explicit, Size = 4, Pack = 1)]
internal struct PicoIcmp4HeaderFields
{
    [FieldOffset(0)] internal byte ParameterPointer;
    [FieldOffset(0)] internal PicoIp4 Gateway;
    [FieldOffset(0)] internal uint Unused;
    [FieldOffset(0)] internal ushort Identifier;
    [FieldOffset(2)] internal ushort Sequence;
    [FieldOffset(0)] internal ushort PathMtuReserved;
    [FieldOffset(2)] internal ushort PathMtu;
    [FieldOffset(0)] internal byte RouterCount;
    [FieldOffset(1)] internal byte RouterEntrySize;
    [FieldOffset(2)] internal ushort RouterLifetime;
}

[StructLayout(LayoutKind.Explicit, Size = 12, Pack = 1)]
internal struct PicoIcmp4DataFields
{
    [FieldOffset(0)] internal uint Timestamp1;
    [FieldOffset(4)] internal uint Timestamp2;
    [FieldOffset(8)] internal uint Timestamp3;
    [FieldOffset(0)] internal uint Ip1;
    [FieldOffset(4)] internal uint Ip2;
    [FieldOffset(8)] internal uint Ip3;
    [FieldOffset(0)] internal uint Router1;
    [FieldOffset(4)] internal uint Router2;
    [FieldOffset(0)] internal uint AddressMask;
    [FieldOffset(0)] internal byte Payload;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoIcmp4Header
{
    internal byte Type;
    internal byte Code;
    internal ushort Checksum;
    internal PicoIcmp4HeaderFields Header;
    internal PicoIcmp4DataFields Data;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PicoIcmp4Stats
{
    internal PicoIp4 Destination;
    internal uint Size;
    internal uint Sequence;
    internal ulong Time;
    internal uint Ttl;
    internal int Error;
}

internal unsafe delegate void PicoIcmp4PingCallback(PicoIcmp4Stats* stats);

internal static unsafe class PicoIcmp4Constants
{
    internal const int PICO_ICMPHDR_DRY_SIZE = 4;
    internal const int PICO_ICMPHDR_UN_SIZE = 8;
    internal const int PICO_ICMP_ECHOREPLY = 0;
    internal const int PICO_ICMP_DEST_UNREACH = 3;
    internal const int PICO_ICMP_SOURCE_QUENCH = 4;
    internal const int PICO_ICMP_REDIRECT = 5;
    internal const int PICO_ICMP_ECHO = 8;
    internal const int PICO_ICMP_TIME_EXCEEDED = 11;
    internal const int PICO_ICMP_PARAMETERPROB = 12;
    internal const int PICO_ICMP_TIMESTAMP = 13;
    internal const int PICO_ICMP_TIMESTAMPREPLY = 14;
    internal const int PICO_ICMP_INFO_REQUEST = 15;
    internal const int PICO_ICMP_INFO_REPLY = 16;
    internal const int PICO_ICMP_ADDRESS = 17;
    internal const int PICO_ICMP_ADDRESSREPLY = 18;
    internal const int PICO_ICMP_UNREACH = 3;
    internal const int PICO_ICMP_SOURCEQUENCH = 4;
    internal const int PICO_ICMP_ROUTERADVERT = 9;
    internal const int PICO_ICMP_ROUTERSOLICIT = 10;
    internal const int PICO_ICMP_TIMXCEED = 11;
    internal const int PICO_ICMP_PARAMPROB = 12;
    internal const int PICO_ICMP_TSTAMP = 13;
    internal const int PICO_ICMP_TSTAMPREPLY = 14;
    internal const int PICO_ICMP_IREQ = 15;
    internal const int PICO_ICMP_IREQREPLY = 16;
    internal const int PICO_ICMP_MASKREQ = 17;
    internal const int PICO_ICMP_MASKREPLY = 18;
    internal const int PICO_ICMP_MAXTYPE = 18;
    internal const int PICO_ICMP_MAXCOOKIE = 65528;
    internal const int PICO_ICMP_UNREACH_NET = 0;
    internal const int PICO_ICMP_UNREACH_HOST = 1;
    internal const int PICO_ICMP_UNREACH_PROTOCOL = 2;
    internal const int PICO_ICMP_UNREACH_PORT = 3;
    internal const int PICO_ICMP_UNREACH_NEEDFRAG = 4;
    internal const int PICO_ICMP_UNREACH_SRCFAIL = 5;
    internal const int PICO_ICMP_UNREACH_NET_UNKNOWN = 6;
    internal const int PICO_ICMP_UNREACH_HOST_UNKNOWN = 7;
    internal const int PICO_ICMP_UNREACH_ISOLATED = 8;
    internal const int PICO_ICMP_UNREACH_NET_PROHIB = 9;
    internal const int PICO_ICMP_UNREACH_HOST_PROHIB = 10;
    internal const int PICO_ICMP_UNREACH_TOSNET = 11;
    internal const int PICO_ICMP_UNREACH_TOSHOST = 12;
    internal const int PICO_ICMP_UNREACH_FILTER_PROHIB = 13;
    internal const int PICO_ICMP_UNREACH_HOST_PRECEDENCE = 14;
    internal const int PICO_ICMP_UNREACH_PRECEDENCE_CUTOFF = 15;
    internal const int PICO_ICMP_REDIRECT_NET = 0;
    internal const int PICO_ICMP_REDIRECT_HOST = 1;
    internal const int PICO_ICMP_REDIRECT_TOSNET = 2;
    internal const int PICO_ICMP_REDIRECT_TOSHOST = 3;
    internal const int PICO_ICMP_TIMXCEED_INTRANS = 0;
    internal const int PICO_ICMP_TIMXCEED_REASS = 1;
    internal const int PICO_ICMP_PARAMPROB_OPTABSENT = 1;
    internal const int PICO_PING_ERR_REPLIED = 0;
    internal const int PICO_PING_ERR_TIMEOUT = 1;
    internal const int PICO_PING_ERR_UNREACH = 2;
    internal const int PICO_PING_ERR_ABORTED = 3;
    internal const int PICO_PING_ERR_PENDING = 0xFFFF;
    internal static int Size => sizeof(PicoIcmp4Header);
}

internal sealed unsafe partial class PicoIcmp4
{
    internal partial int PortUnreachable(PicoFrame* frame);
    internal partial int ProtocolUnreachable(PicoFrame* frame);
    internal partial int DestinationUnreachable(PicoFrame* frame);
    internal partial int MtuExceeded(PicoFrame* frame);
    internal partial int TtlExpired(PicoFrame* frame);
    internal partial int FragmentExpired(PicoFrame* frame);
#if PICO_SUPPORT_PING
    internal partial int Ping(byte* destination, int count, int interval, int timeout, int size, PicoIcmp4PingCallback? callback);
    internal partial int AbortPing(int id);
#endif
#if PICO_SUPPORT_ICMP4
    internal partial int PacketFiltered(PicoFrame* frame);
    internal partial int ParameterProblem(PicoFrame* frame, byte code);
#else
    internal int PacketFiltered(PicoFrame* frame) => -1;
    internal int ParameterProblem(PicoFrame* frame, byte code) => -1;
#endif
    internal partial void Deinitialize();
}
