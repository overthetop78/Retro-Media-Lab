using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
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
        _status = (byte)(Hd63463Constants.ParameterReject | Hd63463Constants.CommandEnd | (error != 0 ? Hd63463Constants.AbnormalEnd : 0));
        Array.Copy(_parameters, 0, _parameters, Hd63463Constants.ResultPrefixBytes, Hd63463Constants.TransferResultBytes);
        _parameters[Hd63463Constants.ResultReservedParameter] = 0;
        _parameters[Hd63463Constants.ResultSubStatusParameter] = error;
        _parameterRead = _parameterWrite = 0;
        UpdateInterrupt();
    }
}
