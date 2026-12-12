namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Paddle
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte ButtonMask = 0x10;
    private const byte OutputMask = 0x70;
    private const byte NibbleMask = 0x0f;
    private const byte ToggleDelay = 2;
    internal const short Center = 128;
}
