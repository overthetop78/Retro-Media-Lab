namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Mouse
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte Identification = 0x0b;
    private const byte LastCounter = 9;
    private const byte WaitDuration = 2;
}
