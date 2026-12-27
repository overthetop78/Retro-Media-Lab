using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _head;

    private int _sector;

    private bool CheckAddress(bool requireIdentifier = true)
    {
        var physicalHead = _parameters[Hd63463Constants.PhysicalHeadParameter];
        if (physicalHead >= _heads[_unit]) { Finish(Hd63463Constants.InvalidHead); return false; }
        var image = Image;
        if (image is null) { Finish(Hd63463Constants.NotReady); return false; }
        var trackBytes = (long)image.SectorsPerTrack * image.SectorSize;
        if (image.SectorSize < Hd63463Constants.BufferBytes || image.SectorSize % Hd63463Constants.BufferBytes != 0
            || image.Cylinders <= 0 || image.Heads <= 0 || image.SectorsPerTrack <= 0
            || trackBytes % RecordBytes != 0)
        { Finish(Hd63463Constants.InvalidParameter); return false; }
        if (requireIdentifier && !IsIdentifierPresent(image))
        { Finish(Hd63463Constants.Timeout); return false; }
        return true;
    }
}
