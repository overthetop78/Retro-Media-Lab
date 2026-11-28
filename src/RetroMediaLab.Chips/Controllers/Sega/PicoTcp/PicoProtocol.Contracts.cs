namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal enum PicoProtocolLayer
{
    Datalink = 2,
    Network = 3,
    Transport = 4,
    Socket = 5,
}

internal enum PicoError
{
    NoError = 0,
    Permission = 1,
    NoEntry = 2,
    Interrupted = 4,
    Io = 5,
    NoDeviceOrAddress = 6,
    Again = 11,
    OutOfMemory = 12,
    Access = 13,
    Fault = 14,
    Busy = 16,
    Exists = 17,
    Invalid = 22,
    NoNetwork = 64,
    Protocol = 71,
    NoProtocolOption = 92,
    ProtocolNotSupported = 93,
    OperationNotSupported = 95,
    AddressInUse = 98,
    AddressNotAvailable = 99,
    NetworkDown = 100,
    NetworkUnreachable = 101,
    ConnectionReset = 104,
    IsConnected = 106,
    NotConnected = 107,
    Shutdown = 108,
    TimedOut = 110,
    ConnectionRefused = 111,
    HostDown = 112,
    HostUnreachable = 113,
    InProgress = 115,
}

internal unsafe delegate PicoFrame* PicoProtocolAllocate(PicoProtocol self, void* device, ushort size);
internal unsafe delegate int PicoProtocolHandleFrame(PicoProtocol self, PicoFrame* frame);
internal delegate ushort PicoProtocolGetMtu(PicoProtocol self);

internal sealed unsafe class PicoProtocol
{
    internal const int MaxNameLength = 16;
    internal readonly byte[] Name = new byte[MaxNameLength];
    internal uint Hash;
    internal PicoProtocolLayer Layer;
    internal ushort Number;
    internal PicoQueue Input = null!;
    internal PicoQueue Output = null!;
    internal PicoProtocolAllocate Allocate = null!;
    internal PicoProtocolHandleFrame Push = null!;
    internal PicoProtocolHandleFrame ProcessOutput = null!;
    internal PicoProtocolHandleFrame ProcessInput = null!;
    internal PicoProtocolGetMtu GetMtu = null!;

    internal static bool IsIpv6(PicoFrame* frame) =>
        frame != null && frame->NetworkHeader != null && (*frame->NetworkHeader & 0xf0) == 0x60;

    internal static bool IsIpv4(PicoFrame* frame) =>
        frame != null && frame->NetworkHeader != null && (*frame->NetworkHeader & 0xf0) == 0x40;
}

internal sealed partial class PicoProtocolScheduler
{
    internal const int DirectionIn = 1;
    internal const int DirectionOut = 2;

    internal static partial int ProtocolsLoop(int score);
    internal partial void Initialize(PicoProtocol? protocol);
    internal partial void Deinitialize();
    internal partial int DatalinkLoop(int score, int direction);
    internal partial int NetworkLoop(int score, int direction);
    internal partial int TransportLoop(int score, int direction);
    internal partial int SocketLoop(int score, int direction);
}
