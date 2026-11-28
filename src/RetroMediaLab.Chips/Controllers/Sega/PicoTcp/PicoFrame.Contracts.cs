using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PicoFrame
{
    internal PicoFrame* Next;
    internal byte* Buffer;
    internal uint BufferLength;
    internal byte* Start;
    internal uint Length;
    internal uint* UsageCount;
    internal byte* DatalinkHeader;
    internal byte* NetworkHeader;
    internal ushort NetworkLength;
    internal byte* TransportHeader;
    internal ushort TransportLength;
    internal byte* ApplicationHeader;
    internal ushort ApplicationLength;
    internal void* Device;
    internal ulong Timestamp;
    internal ushort FailureCount;
    internal byte Protocol;
    internal byte Flags;
    internal byte* Payload;
    internal ushort PayloadLength;
#if PICO_SUPPORT_IPV4FRAG || PICO_SUPPORT_IPV6FRAG
    internal ushort Fragment;
#endif
#if PICO_SUPPORT_6LOWPAN
    internal uint Hash;
    internal PicoLinkLayerAddress Source;
    internal PicoLinkLayerAddress Destination;
#endif
    internal void* Socket;
    internal void* Info;
    internal sbyte Priority;
    internal byte TransportFlagsSaved;
    internal delegate*<byte*, void> NotifyFree;
    internal byte SendTtl;
    internal byte SendTos;
    internal PicoIp4 LocalIp;
    internal ushort LocalPort;

    internal const byte Broadcast = 0x01;
    internal const byte ExternalBuffer = 0x02;
    internal const byte ExternalUsageCounter = 0x04;
    internal const byte Sacked = 0x80;
    internal const byte LinkLayerSecurity = 0x40;
    internal const byte SixLowpanFragment = 0x20;

    internal readonly bool IsBroadcast => (Flags & Broadcast) == Broadcast;

    internal static bool IsDigit(byte character) => character is >= (byte)'0' and <= (byte)'9';

    internal static bool IsHex(byte character) =>
        IsDigit(character) || character is >= (byte)'a' and <= (byte)'f'
            or >= (byte)'A' and <= (byte)'F';
}
