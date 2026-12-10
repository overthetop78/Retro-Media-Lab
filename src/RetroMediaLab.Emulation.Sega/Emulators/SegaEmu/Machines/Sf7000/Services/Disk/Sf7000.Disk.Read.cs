using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    private IReadOnlyList<bool> Track()
    {
        if (_tracks[_cylinder] is { } track) return track;
        var cells = new bool[RevolutionCells];
        var revolution = _image!.ReadTrack(_cylinder, 0, MfmEncoding, MfmCellNanoseconds,
            RevolutionNanoseconds, s_encoding).Revolutions[0];
        ulong position = 0;
        foreach (uint interval in revolution.FluxIntervalsNanoseconds)
        {
            position += interval;
            if (position > RevolutionNanoseconds) break;
            // Locate a physical transition in its data-separator window; no MFM decoding here.
            cells[(int)((position - 1) / MfmCellNanoseconds)] = true;
        }
        return _tracks[_cylinder] = cells;
    }
}
