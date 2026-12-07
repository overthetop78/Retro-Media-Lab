using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool _polling;

    private void BeginPolling(int length)
    {
        if (length != 0) { Finish(C.InvalidParameter); return; }
        if (!_initialized) { Finish(C.NotInitialized); return; }
        _polling = true;
        _selected = false;
        _phase = Phase.Polling;
        _status = C.ParameterReject | C.Busy | C.Polling;
        _delay = 0;
        for (var unit = 0; unit < C.UnitCount; unit++)
        {
            if (!_specified[unit]) continue;
            if (_disk(unit) is null) { EndPolling(unit, C.NotReady); return; }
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
        _parameters[C.DriveResultSelection] = (byte)(unit + 1);
        _parameters[C.SeekResultUnits] = _validUnits;
        _parameters[1] = error;
        _parameterRead = _parameterWrite = 0;
        _status = (byte)(C.ParameterReject | (error == 0 ? C.SeekEnd : C.DriveError | C.AbnormalEnd));
        UpdateInterrupt();
    }

    private void DisablePolling()
    {
        _polling = false;
        _phase = Phase.Idle;
        _delay = 0;
        _status = C.ParameterReject;
        UpdateInterrupt();
    }
}
