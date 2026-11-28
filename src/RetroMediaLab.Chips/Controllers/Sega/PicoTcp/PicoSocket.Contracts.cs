using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed class PicoSocketPort(PicoTree sockets, ushort number, ushort protocol)
{
    internal PicoTree Sockets = sockets;
    internal ushort Number = number;
    internal ushort Protocol = protocol;
}

internal delegate void PicoSocketWakeup(ushort events, PicoSocket socket);

internal unsafe class PicoSocket
{
    internal GCHandle Handle;
    internal PicoProtocol? Protocol;
    internal PicoProtocol? Network;
    internal PicoAddress LocalAddress;
    internal PicoAddress RemoteAddress;
    internal ushort LocalPort;
    internal ushort RemotePort;
    internal readonly PicoQueue Input = new();
    internal readonly PicoQueue Output = new();
    internal PicoSocketWakeup? Wakeup;
#if PICO_SUPPORT_TCP
    internal PicoSocket? Backlog;
    internal PicoSocket? Next;
    internal PicoSocket? Parent;
    internal ushort MaxBacklog;
    internal ushort PendingConnections;
#endif
#if PICO_SUPPORT_MCAST
    internal PicoTree? MulticastListen;
#if PICO_SUPPORT_IPV6
    internal PicoTree? MulticastListenIpv6;
#endif
#endif
    internal ushort PendingEvents;
    internal void* Device;
    internal int Id;
    internal ushort State;
    internal ushort Options;
    internal ulong Timestamp;
    internal void* Private;

    internal bool IsIpv4(PicoProtocol ipv4)
    {
#if PICO_SUPPORT_IPV4
        return Network == ipv4;
#else
        return false;
#endif
    }

    internal bool IsIpv6(PicoProtocol ipv6)
    {
#if PICO_SUPPORT_IPV6
        return Network == ipv6;
#else
        return false;
#endif
    }

    internal bool IsUdp(PicoProtocol udp)
    {
#if PICO_SUPPORT_UDP
        return Protocol == udp;
#else
        return false;
#endif
    }

    internal bool IsTcp(PicoProtocol tcp)
    {
#if PICO_SUPPORT_TCP
        return Protocol == tcp;
#else
        return false;
#endif
    }

    internal ushort TcpState => (ushort)(State & PicoSocketConstants.StateTcp);
    internal void EnableOption(int index) => Options |= unchecked((ushort)(1 << index));
    internal void DisableOption(int index) => Options &= unchecked((ushort)~(1 << index));
    internal bool HasOption(int index) => (Options & (1u << index)) != 0;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PicoRemoteEndpoint
{
    internal PicoAddress Address;
    internal ushort Port;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PicoIpMulticastRequest
{
    internal PicoAddress GroupAddress;
    internal PicoAddress LinkAddress;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PicoIpMulticastSourceRequest
{
    internal PicoAddress GroupAddress;
    internal PicoAddress SourceAddress;
    internal PicoAddress LinkAddress;
}

internal static class PicoSocketConstants
{
    internal const int DefaultQueue = 6 * 1024;
    internal const int ShutRead = 1;
    internal const int ShutWrite = 2;
    internal const int ShutReadWrite = 3;

    internal const ushort StateUndefined = 0x0000;
    internal const ushort StateShutLocal = 0x0001;
    internal const ushort StateShutRemote = 0x0002;
    internal const ushort StateBound = 0x0004;
    internal const ushort StateConnected = 0x0008;
    internal const ushort StateClosing = 0x0010;
    internal const ushort StateClosed = 0x0020;

    internal const ushort StateTcp = 0xff00;
    internal const ushort StateTcpUndefined = 0x00ff;
    internal const ushort StateTcpClosed = 0x0100;
    internal const ushort StateTcpListen = 0x0200;
    internal const ushort StateTcpSynSent = 0x0300;
    internal const ushort StateTcpSynReceived = 0x0400;
    internal const ushort StateTcpEstablished = 0x0500;
    internal const ushort StateTcpCloseWait = 0x0600;
    internal const ushort StateTcpLastAck = 0x0700;
    internal const ushort StateTcpFinWait1 = 0x0800;
    internal const ushort StateTcpFinWait2 = 0x0900;
    internal const ushort StateTcpClosing = 0x0a00;
    internal const ushort StateTcpTimeWait = 0x0b00;
    internal const ushort StateTcpArraySize = 0x0c;

    internal const int TcpNoDelay = 1;
    internal const int OptionTcpNoDelay = 0;
    internal const int MulticastExclude = 0;
    internal const int MulticastInclude = 1;
    internal const int MulticastInterface = 32;
    internal const int MulticastTtl = 33;
    internal const int MulticastLoop = 34;
    internal const int AddMembership = 35;
    internal const int DropMembership = 36;
    internal const int UnblockSource = 37;
    internal const int BlockSource = 38;
    internal const int AddSourceMembership = 39;
    internal const int DropSourceMembership = 40;

    internal const int OptionMulticastLoop = 1;
    internal const int OptionKeepIdle = 4;
    internal const int OptionKeepInterval = 5;
    internal const int OptionKeepCount = 6;
    internal const int OptionLinger = 13;
    internal const int OptionReceiveBuffer = 52;
    internal const int OptionSendBuffer = 53;

    internal const byte DefaultMulticastTtl = 1;
    internal const byte DefaultMulticastLoop = 1;
    internal const uint Timeout = 5000;
    internal const uint LingerTimeout = 3000;
    internal const uint BoundTimeout = 30000;

    internal const ushort ShutdownWrite = 0x01;
    internal const ushort ShutdownRead = 0x02;

    internal const ushort EventRead = 1;
    internal const ushort EventWrite = 2;
    internal const ushort EventConnection = 4;
    internal const ushort EventClose = 8;
    internal const ushort EventFin = 0x10;
    internal const ushort EventError = 0x80;
    internal const ushort EventDelete = 0x100;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PicoMessageInfo
{
    internal void* Device;
    internal byte Ttl;
    internal byte Tos;
    internal PicoAddress LocalAddress;
    internal ushort LocalPort;
}

internal unsafe interface IPicoSocketOperations
{
    PicoSocket? Open(ushort network, ushort protocol, PicoSocketWakeup? wakeup);
    int Read(PicoSocket socket, void* buffer, int length);
    int Write(PicoSocket socket, void* buffer, int length);
    int SendTo(PicoSocket socket, void* buffer, int length, void* destination, ushort remotePort);
    int SendToExtended(PicoSocket socket, void* buffer, int length, void* destination, ushort remotePort, PicoMessageInfo* messageInfo);
    int ReceiveFrom(PicoSocket socket, void* buffer, int length, void* origin, ushort* localPort);
    int ReceiveFromExtended(PicoSocket socket, void* buffer, int length, void* origin, ushort* remotePort, PicoMessageInfo* messageInfo);
    int Send(PicoSocket socket, void* buffer, int length);
    int Receive(PicoSocket socket, void* buffer, int length);
    int Bind(PicoSocket socket, void* localAddress, ushort* port);
    int GetName(PicoSocket socket, void* localAddress, ushort* port, ushort* protocol);
    int GetPeerName(PicoSocket socket, void* remoteAddress, ushort* port, ushort* protocol);
    int Connect(PicoSocket socket, void* serverAddress, ushort remotePort);
    int Listen(PicoSocket socket, int backlog);
    PicoSocket? Accept(PicoSocket socket, void* origin, ushort* port);
    sbyte Delete(PicoSocket socket);
    sbyte DeleteImmediate(PicoSocket socket);
    int SetOption(PicoSocket socket, int option, void* value);
    int GetOption(PicoSocket socket, int option, void* value);
    int Shutdown(PicoSocket socket, int mode);
    int Close(PicoSocket socket);
    PicoFrame* AllocateFrame(PicoSocket socket, void* device, ushort length);
    void* GetSocketDevice(PicoSocket socket);
    int ProcessTransportInput(PicoProtocol self, PicoFrame* frame);
    PicoSocket? Clone(PicoSocket socket);
    sbyte Add(PicoSocket socket);
    int TransportError(PicoFrame* frame, byte protocol, int code);
    int Loop(int score);
    PicoSocket? Find(ushort local, ushort remote);
    int IsPortFree(ushort protocol, ushort port, void* address, PicoProtocol network);
    PicoSocketPort? GetPort(ushort protocol, ushort port);
    uint GetMss(PicoSocket socket);
    int SetFamily(PicoSocket socket, ushort family);
    int Count(byte protocol);
    void Deinitialize();
}
