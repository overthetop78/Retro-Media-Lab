using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool LoadFragment(int buffer, bool storeInBuffer)
    {
        var image = Image!;
        var sectorSize = image.SectorSize;
        var address = FragmentAddress(image);

        var index = Math.DivRem(
            address, sectorSize, out var offset);

        var sector = ReadSector(image, index);

        if (sector.IntegrityValid == false &&
            sector.RecordedErrorCheckCode.IsEmpty)
        {
            Finish(Hd63463Constants.DataError);
            return false;
        }

        if (storeInBuffer)
        {
            sector.Data.Span
                .Slice((int)offset, Hd63463Constants.SectorBytes)
                .CopyTo(_buffers[buffer]);
        }

        return _recordOffset != 0 ||
            CheckRecordedData(sector, buffer, storeInBuffer);
    }
}
