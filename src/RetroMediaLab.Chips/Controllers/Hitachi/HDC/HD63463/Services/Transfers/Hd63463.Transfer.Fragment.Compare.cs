using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool StoreOrCompareFragment(int buffer)
    {
        var image = Image!;
        var offset = checked(FragmentAddress(image));
        var index = offset / image.SectorSize;
        if (_phase == Phase.Comparing)
        {
            var original = image.ReadSectorAsync(index).GetAwaiter().GetResult();
            if (original.IntegrityValid == false && original.RecordedErrorCheckCode.IsEmpty)
            { Finish(C.DataError); return false; }
            if (_recordOffset == 0 && !CheckRecordedData(original, buffer, storeInBuffer: false)) return false;
            if (_readFieldStatus != 0) { Finish(_readFieldStatus); return false; }
            if (!original.Data.Span.Slice((int)(offset % image.SectorSize), C.SectorBytes).SequenceEqual(_buffers[buffer]))
            { Finish(C.DataCompareError); return false; }
        }
        else StoreFragment(_buffers[buffer]);
        return true;
    }
}
