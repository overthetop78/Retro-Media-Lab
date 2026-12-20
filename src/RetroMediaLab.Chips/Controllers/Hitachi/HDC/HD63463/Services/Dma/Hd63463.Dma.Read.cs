using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public ushort ReadDma(bool done = false)
    {
        if (!_drq || _phase is not (Phase.Reading or Phase.ReadBuffer or Phase.ReadIdentifierBuffer)) return ushort.MaxValue;
        var cycleSteal = (_specification[Hd63463Constants.ModeParameter] & Hd63463Constants.DmaBurst) == 0;
        if (cycleSteal) SetDrq(false);
        try
        {
            if (_phase == Phase.ReadIdentifierBuffer)
            {
                var identifier = ReadIdentifierWord();
                if (done && Busy) Finish();
                return identifier;
            }
            if (_phase == Phase.ReadBuffer)
            {
                var buffered = ReadBufferWord();
                if (done) CompleteBufferDma();
                return buffered;
            }
            return ReadRecordWord(done);
        }
        finally
        {
            if (cycleSteal && DmaRequestPending) SetDrq(true);
        }
    }
}
