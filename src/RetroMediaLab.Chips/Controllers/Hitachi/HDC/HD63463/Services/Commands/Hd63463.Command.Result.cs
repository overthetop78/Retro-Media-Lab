using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void Finish(byte error = 0)
    {
        SetDrq(false);
        ResetRecord();
        _polling = false;
        _delay = 0;
        _phase = Phase.Idle;
        _status = (byte)(C.ParameterReject | C.CommandEnd | (error != 0 ? C.AbnormalEnd : 0));
        Array.Copy(_parameters, 0, _parameters, C.ResultPrefixBytes, C.TransferResultBytes);
        _parameters[0] = 0;
        _parameters[1] = error;
        _parameterRead = _parameterWrite = 0;
        UpdateInterrupt();
    }
}
