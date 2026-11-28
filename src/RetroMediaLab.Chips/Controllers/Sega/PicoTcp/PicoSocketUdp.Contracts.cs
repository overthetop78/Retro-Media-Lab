namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal unsafe interface IPicoSocketUdpProtocol
{
    PicoSocket? Open();
    int Deliver(PicoSocketPort port, PicoFrame* frame, bool discardOnFailure = true);

#if PICO_SUPPORT_UDP
    int SetOption(PicoSocket socket, int option, void* value);
    int GetOption(PicoSocket socket, int option, void* value);
#endif
}

internal static unsafe class PicoSocketUdp
{
    internal static ushort Receive(PicoUdp udp, PicoSocket socket, void* buffer, ushort length, void* source, ushort* port)
    {
#if PICO_SUPPORT_UDP
        return udp.Receive(socket, buffer, length, source, port, null);
#else
        return 0;
#endif
    }

#if !PICO_SUPPORT_UDP
    internal static int GetOption(PicoSocket socket, int option, void* value) => -1;
    internal static int SetOption(PicoSocket socket, int option, void* value) => -1;
#endif
}
