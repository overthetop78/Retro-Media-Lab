namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

/// <summary>Reserved Z80 data in the historical Pico machine context.</summary>
internal static class PicoLegacyCpuConstants
{
    internal const int ProgramCounterOffset = 0;
    internal const int StackPointerOffset = sizeof(uint);
    internal const int HlOffset = 5 * sizeof(uint);
    internal const int FlagsOffset = 13 * sizeof(uint);
    internal const int RefreshOffset = FlagsOffset;
    internal const int IrqOffset = FlagsOffset + 9;
    internal const int FlagsEnd = FlagsOffset + 11;
    internal const int CyclesOffset = (FlagsEnd + 3) & ~3;
    internal const int StorageBytes = CyclesOffset + sizeof(uint);
}
