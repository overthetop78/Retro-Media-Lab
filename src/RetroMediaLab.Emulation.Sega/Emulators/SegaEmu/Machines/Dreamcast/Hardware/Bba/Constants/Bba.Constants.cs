namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private static ReadOnlySpan<byte> DefaultMacAddress => [0x0c, 0x0a, 0x0f, 0x0e, 0, 0];
    private const int RxQueueMax = 64;
    private const int RxPollCycles = 200000;
    private const int EthernetAddressLength = 6;
    private const int MaxEthernetFrameSize = 1514;
}
