namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed partial class DreamcastFlashChip
{
    private enum FlashState
    {
        Normal,
        ReadAmdId1,
        ReadAmdId2,
        ByteProgram,
        EraseAmd1,
        EraseAmd2,
        EraseAmd3,
        SelectMode
    }
}
