namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private const uint MainCyclesPerLine = 3420;
    private const int BootLatchOffset = 0x72;
    private const uint ProgramBankMask = 0xc0;
    private const int ProgramBankShift = 11;
    private const int MemoryPageSize = 0x10000;
}
