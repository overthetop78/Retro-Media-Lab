namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_TCP
internal unsafe interface IPicoTcpTransport
{
    PicoProtocol Protocol { get; }
    PicoSocket? Open(ushort family);
    int GetReceiveBufferSize(PicoSocket socket, uint* size);
    int GetSendBufferSize(PicoSocket socket, uint* size);
    void SetReceiveBufferSize(PicoSocket socket, uint size);
    void SetSendBufferSize(PicoSocket socket, uint size);
    void SetKeepAliveProbes(PicoSocket socket, uint count);
    void SetKeepAliveTime(PicoSocket socket, uint time);
    void SetKeepAliveInterval(PicoSocket socket, uint interval);
    void SetLinger(PicoSocket socket, uint value);
    void CleanupQueues(PicoSocket socket);
    void Input(PicoSocket socket, PicoFrame* frame);
    bool IsReceiveQueueEmpty(PicoSocket socket);
    int Read(PicoSocket socket, void* buffer, uint length);
    void UpdateFlags(PicoFrame* frame, PicoSocket socket);
}

internal sealed unsafe partial class PicoSocketTcp
{
    private readonly IPicoTcpTransport _transport;
    private readonly Action<PicoError> _setError;

    internal PicoSocketTcp(IPicoTcpTransport transport, Action<PicoError> setError)
    {
        _transport = transport;
        _setError = setError;
    }

    internal static bool IsNagleEnabled(PicoSocket socket) => !socket.HasOption(PicoSocketConstants.OptionTcpNoDelay);
    internal partial int SetOption(PicoSocket socket, int option, void* value);
    internal partial int GetOption(PicoSocket socket, int option, void* value);
    internal partial int Deliver(PicoSocketPort port, PicoFrame* frame);
    internal static partial void Delete(PicoSocket socket);
    internal partial void Cleanup(PicoSocket socket);
    internal partial PicoSocket? Open(ushort family);
    internal partial int Read(PicoSocket socket, void* buffer, uint length);
    internal partial void UpdateFlags(PicoFrame* frame, PicoSocket socket);
}
#else
internal sealed unsafe partial class PicoSocketTcp
{
    internal static bool IsNagleEnabled(PicoSocket socket) => false;
    internal int SetOption(PicoSocket socket, int option, void* value) => -1;
    internal int GetOption(PicoSocket socket, int option, void* value) => -1;
    internal int Deliver(PicoSocketPort port, PicoFrame* frame) => -1;
    internal static void Delete(PicoSocket socket) { }
    internal void Cleanup(PicoSocket socket) { }
    internal PicoSocket? Open(ushort family) => null;
    internal int Read(PicoSocket socket, void* buffer, uint length) => -1;
    internal void UpdateFlags(PicoFrame* frame, PicoSocket socket) { }
}
#endif
