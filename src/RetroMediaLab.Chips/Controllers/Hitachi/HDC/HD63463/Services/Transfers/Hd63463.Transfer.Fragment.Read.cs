using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool LoadFragment(int buffer, bool storeInBuffer)
    {
        var image = Image!;
        var offset = checked(FragmentAddress(image));
        var sector = image.ReadSectorAsync(offset / image.SectorSize).GetAwaiter().GetResult();
        if (sector.IntegrityValid == false && sector.RecordedErrorCheckCode.IsEmpty)
        { Finish(C.DataError); return false; }
        if (storeInBuffer)
            sector.Data.Span.Slice((int)(offset % image.SectorSize), C.SectorBytes).CopyTo(_buffers[buffer]);
        return _recordOffset != 0 || CheckRecordedData(sector, buffer, storeInBuffer);
    }
}
