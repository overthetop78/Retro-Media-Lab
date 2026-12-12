namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal sealed partial class MdCartridge
{
    private const int JCartFirstController = 5;
    private const int JCartSecondController = 6;
    private const uint JCartDataMask = 0x3f;
    private const byte JCartTh = 0x40;
    private const byte JCartDisconnectedData = 0x7f;
    private const uint JCartThInputMask = 1;
    private const int JCartThShift = 6;
    private const int JCartSecondControllerShift = 8;
}
