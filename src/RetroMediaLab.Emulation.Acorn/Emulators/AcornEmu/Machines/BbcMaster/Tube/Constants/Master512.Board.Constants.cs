namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Constants;

internal static class Master512BoardConstants
{
    internal const int CyclesPerHostCycle = 5;
    internal const int RamBytes = 524288;
    internal const int RomBytes = 16384;
    internal const int AddressMask = 0xfffff;
    internal const int RomStart = 0xc0000;
    internal const int RamMirrorStart = 0x80000;
    internal const int RamMirrorOffset = 0x40000;
    internal const int TubePort = 0x80;
}
