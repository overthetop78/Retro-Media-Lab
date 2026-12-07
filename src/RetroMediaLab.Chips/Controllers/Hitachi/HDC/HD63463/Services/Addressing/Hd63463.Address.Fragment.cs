using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private long FragmentAddress(IDiskSectors image) =>
        ((long)_tracks[_unit] * image.Heads + _parameters[C.PhysicalHeadParameter])
        * image.SectorsPerTrack * image.SectorSize + (long)PhysicalRecord * RecordBytes + _recordOffset;
}
