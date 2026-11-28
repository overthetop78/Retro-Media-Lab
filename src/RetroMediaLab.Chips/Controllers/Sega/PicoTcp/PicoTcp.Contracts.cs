using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoTcpHeader
{
    internal PicoTransportAddress Transport;
    internal uint Sequence;
    internal uint Acknowledgement;
    internal byte Length;
    internal byte Flags;
    internal ushort ReceiveWindow;
    internal ushort Checksum;
    internal ushort Urgent;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoTcpPseudoHeaderIpv4
{
    internal PicoIp4 Source;
    internal PicoIp4 Destination;
    internal ushort TcpLength;
    internal byte Reserved;
    internal byte Protocol;
}

internal static class PicoTcpConstants
{
    internal const int HeaderSize = 20;
    internal const int SynOptionsSize = 20;
    internal static unsafe uint PackedHeaderSize => (uint)sizeof(PicoTcpHeader);

    internal const byte OptionEnd = 0x00;
    internal const int OptionEndLength = 1;
    internal const byte OptionNoop = 0x01;
    internal const int OptionNoopLength = 1;
    internal const byte OptionMss = 0x02;
    internal const int OptionMssLength = 4;
    internal const byte OptionWindowScale = 0x03;
    internal const int OptionWindowScaleLength = 3;
    internal const byte OptionSackPermitted = 0x04;
    internal const int OptionSackPermittedLength = 2;
    internal const byte OptionSack = 0x05;
    internal const int OptionSackLength = 2;
    internal const byte OptionTimestamp = 0x08;
    internal const int OptionTimestampLength = 10;

    internal const byte Fin = 0x01;
    internal const byte Syn = 0x02;
    internal const byte Rst = 0x04;
    internal const byte Psh = 0x08;
    internal const byte Ack = 0x10;
    internal const byte Urg = 0x20;
    internal const byte Ecn = 0x40;
    internal const byte Cwr = 0x80;

    internal const byte SynAck = Syn | Ack;
    internal const byte PshAck = Psh | Ack;
    internal const byte FinAck = Fin | Ack;
    internal const byte FinPshAck = Fin | Psh | Ack;
    internal const byte RstAck = Rst | Ack;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoTcpOption
{
    internal byte Kind;
    internal byte Length;
}

internal unsafe interface IPicoTcpProtocol
{
    PicoProtocol Protocol { get; }

    PicoSocket? Open(ushort family);
    uint Read(PicoSocket socket, void* buffer, uint length);
    int InitializeConnection(PicoSocket socket);
    int Input(PicoSocket socket, PicoFrame* frame);
    ushort Checksum(PicoFrame* frame);
    ushort ChecksumIpv4(PicoFrame* frame);
#if PICO_SUPPORT_IPV6
    ushort ChecksumIpv6(PicoFrame* frame);
#endif
    ushort Overhead(PicoSocket socket);
    int Output(PicoSocket socket, int loopScore);
    int IsReceiveQueueEmpty(PicoSocket socket);
    int ReplyReset(PicoFrame* frame);
    void CleanupQueues(PicoSocket socket);
    void NotifyClosing(PicoSocket socket);
    void UpdateFlags(PicoFrame* frame, PicoSocket socket);
    int SetReceiveBufferSize(PicoSocket socket, uint value);
    int SetSendBufferSize(PicoSocket socket, uint value);
    int GetReceiveBufferSize(PicoSocket socket, uint* value);
    int GetSendBufferSpace(PicoSocket socket, uint* value);
    int GetSendBufferSize(PicoSocket socket, uint* value);
    int SetKeepAliveProbes(PicoSocket socket, uint value);
    int SetKeepAliveInterval(PicoSocket socket, uint value);
    int SetKeepAliveTime(PicoSocket socket, uint value);
    int SetLinger(PicoSocket socket, uint value);
    ushort GetSocketMss(PicoSocket socket);
    int CheckListenClose(PicoSocket socket);
    void Deinitialize();
}
