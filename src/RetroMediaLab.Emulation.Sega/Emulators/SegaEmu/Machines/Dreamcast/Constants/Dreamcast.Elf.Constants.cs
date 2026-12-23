namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastElfConstants
{
    internal const int MaximumImageBytes = 16 * 1024 * 1024;
    internal const ushort SuperHMachine = 42;
    internal const uint LoadableSegment = 1;
    internal const string SegmentAddressDiagnostic = "{0} ELF[{1}] p_vaddr={2:x} p_memsz={3:x}";
}