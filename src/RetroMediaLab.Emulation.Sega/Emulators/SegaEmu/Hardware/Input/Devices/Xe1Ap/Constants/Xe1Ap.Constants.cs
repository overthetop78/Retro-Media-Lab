namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Xe1Ap
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseBit = 0x10;
    private const byte LastCounter = 11;
    private const byte TransferLatency = 3;
    internal const short Center = 128;
}
