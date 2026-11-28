using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoIp4
{
    internal uint Address;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct PicoIp6
{
    internal fixed byte Address[PicoConstants.Ipv6Size];
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
internal struct PicoAddress
{
    [FieldOffset(0)] internal PicoIp4 Ipv4;
    [FieldOffset(0)] internal PicoIp6 Ipv6;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct PicoEth
{
    internal fixed byte Address[PicoConstants.EthernetSize];
    internal fixed byte Padding[2];
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoSixLowpanShort
{
    internal ushort Address;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct PicoSixLowpanExtended
{
    internal fixed byte Address[PicoAddressing.SixLowpanExtendedSize];
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
internal unsafe struct PicoSixLowpanAddress
{
    [FieldOffset(0)] internal fixed byte Data[PicoAddressing.SixLowpanExtendedSize];
    [FieldOffset(0)] internal PicoSixLowpanShort Short;
    [FieldOffset(0)] internal PicoSixLowpanExtended Extended;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoSixLowpanInfo
{
    internal PicoSixLowpanShort ShortAddress;
    internal PicoSixLowpanExtended ExtendedAddress;
    internal PicoSixLowpanShort PanId;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoIeee802154
{
    internal PicoSixLowpanAddress Address;
    internal byte Mode;
}

internal enum PicoLinkLayerMode
{
    Ethernet = 0,
#if PICO_SUPPORT_802154
    Ieee802154,
#endif
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
internal struct PicoLinkLayerAddress
{
    [FieldOffset(0)] internal PicoEth Ethernet;
    [FieldOffset(0)] internal PicoIeee802154 Pan;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoTransportAddress
{
    internal ushort SourcePort;
    internal ushort DestinationPort;
}

internal static class PicoAddressing
{
    internal static ReadOnlySpan<byte> EthernetAll => [0xff, 0xff, 0xff, 0xff, 0xff, 0xff];

    internal const byte SixLowpanNone = 0;
    internal const byte SixLowpanReserved = 1;
    internal const byte SixLowpanShort = 2;
    internal const byte SixLowpanExtended = 3;
    internal const int SixLowpanShortSize = 2;
    internal const int SixLowpanExtendedSize = 8;

    internal static int SixLowpanSize(byte mode) => mode switch
    {
        SixLowpanShort => SixLowpanShortSize,
        SixLowpanExtended => SixLowpanExtendedSize,
        _ => 0
    };

    internal static bool IsShortInterfaceIdentifier(ReadOnlySpan<byte> identifier) =>
        identifier[2] == 0 && identifier[3] == 0xff && identifier[4] == 0xfe && identifier[5] == 0;

    internal const byte ProtocolIpv4 = 0;
    internal const byte ProtocolIcmp4 = 1;
    internal const byte ProtocolIgmp = 2;
    internal const byte ProtocolTcp = 6;
    internal const byte ProtocolUdp = 17;
    internal const byte ProtocolIpv6 = 41;
    internal const byte ProtocolIcmp6 = 58;
}
