using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool _polling;

    private void BeginPolling(int length)
    {
        if (length != 0) { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!_initialized) { Finish(Hd63463Constants.NotInitialized); return; }
        _polling = true;
        _selected = false;
        _phase = Phase.Polling;
        _status = Hd63463Constants.ParameterReject | Hd63463Constants.Busy | Hd63463Constants.Polling;
        _delay = 0;
        for (var unit = 0; unit < Hd63463Constants.UnitCount; unit++)
        {
            if (!_specified[unit]) continue;
            if (_disk(unit) is null) { EndPolling(unit, Hd63463Constants.NotReady); return; }
            if ((_completedSeeks & UnitBit(unit)) != 0) { EndPolling(unit); return; }
        }
    }

    private void EndPolling(int unit, byte error = 0)
    {
        _polling = false;
        _phase = Phase.Idle;
        _delay = 0;
        _completedSeeks &= (byte)~UnitBit(unit);
        if (error != 0) _validUnits &= (byte)~UnitBit(unit);
        Array.Clear(_parameters);
        _parameters[Hd63463Constants.DriveResultSelection] = (byte)(unit + 1);
        _parameters[Hd63463Constants.SeekResultUnits] = _validUnits;
        _parameters[Hd63463Constants.ResultSubStatusParameter] = error;
        _parameterRead = _parameterWrite = 0;
        _status = (byte)(Hd63463Constants.ParameterReject | (error == 0 ? Hd63463Constants.SeekEnd : Hd63463Constants.DriveError | Hd63463Constants.AbnormalEnd));
        UpdateInterrupt();
    }

    private void DisablePolling()
    {
        _polling = false;
        _phase = Phase.Idle;
        _delay = 0;
        _status = Hd63463Constants.ParameterReject;
        UpdateInterrupt();
    }
}
