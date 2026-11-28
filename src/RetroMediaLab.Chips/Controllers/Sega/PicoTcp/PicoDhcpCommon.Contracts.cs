using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct PicoDhcpHeader
{
    internal byte Op;
    internal byte HardwareType;
    internal byte HardwareLength;
    internal byte Hops;
    internal uint TransactionId;
    internal ushort Seconds;
    internal ushort Flags;
    internal uint ClientAddress;
    internal uint YourAddress;
    internal uint ServerAddress;
    internal uint GatewayAddress;
    internal fixed byte HardwareAddress[6];
    internal fixed byte HardwareAddressPadding[10];
    internal fixed byte Hostname[64];
    internal fixed byte BootpFileName[128];
    internal uint Magic;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoDhcpOption
{
    internal byte Code;
    internal byte Length;
    internal PicoDhcpOptionExtension Extension;
}

[StructLayout(LayoutKind.Explicit, Pack = 1)]
internal struct PicoDhcpOptionExtension
{
    [FieldOffset(0)] internal uint Netmask;
    [FieldOffset(0)] internal uint Router;
    [FieldOffset(0)] internal uint Dns1;
    [FieldOffset(0)] internal uint Dns2;
    [FieldOffset(0)] internal uint Broadcast;
    [FieldOffset(0)] internal uint RequestedIp;
    [FieldOffset(0)] internal uint LeaseTime;
    [FieldOffset(0)] internal byte OptionOverload;
    [FieldOffset(0)] internal byte TftpServer;
    [FieldOffset(0)] internal byte BootFile;
    [FieldOffset(0)] internal byte MessageType;
    [FieldOffset(0)] internal uint ServerId;
    [FieldOffset(0)] internal byte ParameterList;
    [FieldOffset(0)] internal byte Message;
    [FieldOffset(0)] internal ushort MaximumMessageSize;
    [FieldOffset(0)] internal uint RenewalTime;
    [FieldOffset(0)] internal uint RebindingTime;
    [FieldOffset(0)] internal byte VendorId;
    [FieldOffset(0)] internal byte ClientId;
    [FieldOffset(0)] internal byte Text;
}

internal unsafe delegate byte PicoDhcpGetNextOption(byte* begin, byte* data, int* length, byte** next);

internal static partial class PicoDhcpCommon
{
    internal static readonly ushort ServerPort = BinaryPrimitives.ReverseEndianness((ushort)67);
    internal static readonly ushort ClientPort = BinaryPrimitives.ReverseEndianness((ushort)68);
    internal static readonly uint MagicCookie = BinaryPrimitives.ReverseEndianness(0x63825363u);
    internal const byte EthernetHardwareType = 1;
    internal const ushort BroadcastFlag = 0x8000;

    internal const byte OptPad = 0x00;
    internal const byte OptNetmask = 0x01;
    internal const byte OptTime = 0x02;
    internal const byte OptRouter = 0x03;
    internal const byte OptDns = 0x06;
    internal const byte OptHostname = 0x0c;
    internal const byte OptDomainName = 0x0f;
    internal const byte OptMtu = 0x1a;
    internal const byte OptBroadcast = 0x1c;
    internal const byte OptNetBiosNameServer = 0x2c;
    internal const byte OptNetBiosScope = 0x2f;
    internal const byte OptRequestedIp = 0x32;
    internal const byte OptLeaseTime = 0x33;
    internal const byte OptOverload = 0x34;
    internal const byte OptMessageType = 0x35;
    internal const byte OptServerId = 0x36;
    internal const byte OptParameterList = 0x37;
    internal const byte OptMessage = 0x38;
    internal const byte OptMaximumMessageSize = 0x39;
    internal const byte OptRenewalTime = 0x3a;
    internal const byte OptRebindingTime = 0x3b;
    internal const byte OptVendorId = 0x3c;
    internal const byte OptClientId = 0x3d;
    internal const byte OptDomainSearch = 0x77;
    internal const byte OptStaticRoute = 0x79;
    internal const byte OptEnd = 0xff;

    internal const byte OptionHeaderLength = 2;
    internal const byte NetmaskLength = 6;
    internal const byte RouterLength = 6;
    internal const byte DnsLength = 6;
    internal const byte BroadcastLength = 6;
    internal const byte RequestedIpLength = 6;
    internal const byte LeaseTimeLength = 6;
    internal const byte OverloadLength = 3;
    internal const byte MessageTypeLength = 3;
    internal const byte ServerIdLength = 6;
    internal const byte ParameterListLength = 9;
    internal const byte MaximumMessageSizeLength = 4;
    internal const byte RenewalTimeLength = 6;
    internal const byte RebindingTimeLength = 6;
    internal const byte EndLength = 1;

    internal const byte OpRequest = 1;
    internal const byte OpReply = 2;
    internal const byte MessageDiscover = 1;
    internal const byte MessageOffer = 2;
    internal const byte MessageRequest = 3;
    internal const byte MessageDecline = 4;
    internal const byte MessageAck = 5;
    internal const byte MessageNak = 6;
    internal const byte MessageRelease = 7;
    internal const byte MessageInform = 8;
    internal const byte EventT1 = 9;
    internal const byte EventT2 = 10;
    internal const byte EventLease = 11;
    internal const byte EventRetransmit = 12;
    internal const byte EventNone = 0xff;

    internal static unsafe Span<byte> OptionAt(Span<byte> packet, int offset) => packet[(sizeof(PicoDhcpHeader) + offset)..];

    internal static partial int NextOption(ReadOnlySpan<byte> options, ref int offset);
    internal static partial bool AreOptionsValid(ReadOnlySpan<byte> options);
    internal static partial byte WriteNetmask(Span<byte> option, uint address);
    internal static partial byte WriteRouter(Span<byte> option, uint address);
    internal static partial byte WriteDns(Span<byte> option, uint address);
    internal static partial byte WriteBroadcast(Span<byte> option, uint address);
    internal static partial byte WriteRequestedIp(Span<byte> option, uint address);
    internal static partial byte WriteLeaseTime(Span<byte> option, uint time);
    internal static partial byte WriteMessageType(Span<byte> option, byte type);
    internal static partial byte WriteServerId(Span<byte> option, uint address);
    internal static partial byte WriteParameterList(Span<byte> option);
    internal static partial byte WriteMaximumMessageSize(Span<byte> option, ushort size);
    internal static partial byte WriteEnd(Span<byte> option);
}
