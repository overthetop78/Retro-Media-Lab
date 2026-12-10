using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants;

internal static class Sf7000DiskConstants
{
    internal const uint RevolutionNanoseconds = 200_000_000;
    internal const uint MfmCellNanoseconds = 2_000;
    internal const uint NanosecondsPerControllerTick = 125;
    internal const string MfmEncoding = "iso.mfm";
    internal const string DiskFormat = "sega.sf7000";
    internal const int Cylinders = 40;
    internal const int SectorsPerTrack = 16;
    internal const int SectorSize = 256;
    internal const int CellTicks = 16; // 2 microseconds at the FDC's 8 MHz clock.
    internal const int RevolutionCells = C.ReferenceClockHz * 60 / 300 / CellTicks;
    internal const int IndexCells = C.ReferenceClockHz / 500 / CellTicks;
}
