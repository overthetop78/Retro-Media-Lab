using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _head;

    private int _sector;

    private bool CheckAddress(bool requireIdentifier = true)
    {
        var physicalHead = _parameters[C.PhysicalHeadParameter];
        if (physicalHead >= _heads[_unit]) { Finish(C.InvalidHead); return false; }
        var image = Image;
        if (image is null) { Finish(C.NotReady); return false; }
        var trackBytes = (long)image.SectorsPerTrack * image.SectorSize;
        if (image.SectorSize < C.SectorBytes || image.SectorSize % C.SectorBytes != 0
            || image.Cylinders <= 0 || image.Heads <= 0 || image.SectorsPerTrack <= 0
            || trackBytes % RecordBytes != 0)
        { Finish(C.InvalidParameter); return false; }
        if (requireIdentifier && !IdentifierPresent)
        { Finish(C.Timeout); return false; }
        return true;
    }
}
