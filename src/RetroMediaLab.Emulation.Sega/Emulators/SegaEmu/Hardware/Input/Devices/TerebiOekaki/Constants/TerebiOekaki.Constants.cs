namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class TerebiOekaki
{
    private const ushort BusyBit = 0x8000;
    private const ushort PenReleasedBit = 0x0100;
    private const ushort PenButton = 0x0010;
    internal const short Center = 128;
}
