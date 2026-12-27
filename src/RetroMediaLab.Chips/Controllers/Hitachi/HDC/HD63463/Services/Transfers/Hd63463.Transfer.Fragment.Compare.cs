using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool StoreOrCompareFragment(int buffer)
    {
        if (_phase != Phase.Comparing)
        {
            StoreFragment(_buffers[buffer]);
            return true;
        }

        var image = Image!;
        var sectorSize = image.SectorSize;

        var index = Math.DivRem(
            FragmentAddress(image),
            sectorSize,
            out var offset);

        var original = ReadSector(image, index);

        var data = original.Data.Span;
        if (data.Length != sectorSize ||
            ((original.DataIntegrityValid ?? original.IntegrityValid) == false && original.RecordedErrorCheckCode.IsEmpty))
        {
            Finish(Hd63463Constants.DataError);
            return false;
        }

        if (_recordOffset == 0 &&
            !CheckRecordedData(
                original, sectorSize, buffer, storeInBuffer: false))
        {
            return false;
        }

        if (_readFieldStatus != 0)
        {
            Finish(_readFieldStatus);
            return false;
        }

        if (!data
            .Slice((int)offset, Hd63463Constants.BufferBytes)
            .SequenceEqual(_buffers[buffer]))
        {
            Finish(Hd63463Constants.DataCompareError);
            return false;
        }

        return true;
    }
}
