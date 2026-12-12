namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class GraphicBoard
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte IdleState = 0x7f;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseMask = 7;
    private const byte BusyResponse = Th | Tr;
    internal const short Center = 128;
}
