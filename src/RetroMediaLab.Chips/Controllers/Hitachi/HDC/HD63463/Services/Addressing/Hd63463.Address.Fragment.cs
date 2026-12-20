using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.IO;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private long FragmentAddress(IDiskSectors image)
    {
        var cylinder = _tracks[_unit];
        var head = _parameters[Hd63463Constants.PhysicalHeadParameter];

        if (image.SectorSize == RecordBytes &&
            _phase != Phase.Formatting)
        {
            var sectors = _recordTrackSectors ?? throw new InvalidDataException();

            var record = PhysicalRecord;

            if ((uint)record >= (uint)sectors.Count)
                throw new InvalidDataException();

            return checked(
                sectors[record] * image.SectorSize
                + _recordOffset);
        }

        return checked(
            ((long)cylinder * image.Heads + head)
            * image.SectorsPerTrack * image.SectorSize
            + (long)PhysicalRecord * RecordBytes
            + _recordOffset);
    }
}
