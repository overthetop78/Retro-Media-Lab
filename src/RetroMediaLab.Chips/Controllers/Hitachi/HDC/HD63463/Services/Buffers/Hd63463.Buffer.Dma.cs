using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CompleteBufferDma()
    {
        SetDrq(false);
        _phase = Phase.Idle;
        _status = Hd63463Constants.ParameterReject | Hd63463Constants.CommandEnd;
        _parameterRead = _parameterWrite = 0;
        UpdateInterrupt();
    }
}
