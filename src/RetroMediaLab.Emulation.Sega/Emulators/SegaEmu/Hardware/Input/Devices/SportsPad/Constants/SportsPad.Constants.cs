namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SportsPad
{
    private const byte Th = 0x40;
    private const byte ButtonMask = 0x30;
    private const byte OutputMask = 0x70;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseMask = 3;
    internal const short Center = 128;
}
