using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CheckDrive(int length)
    {
        if (length < C.DriveParameterLength) { Finish(C.InvalidParameter); return; }
        if (_parameters[C.DriveParameter] == 0)
        {
            _selected = false;
            Array.Clear(_parameters);
            _status = 0;
            _phase = Phase.Idle;
            return;
        }
        if (!SelectDrive()) return;
        Array.Clear(_parameters);
        _parameters[C.DriveResultSelection] = (byte)(_unit + 1);
        _parameters[C.DriveResultSignals] = (byte)(C.DriveReady
            | (_seekDelays[_unit] == 0 ? C.DriveSeekComplete : 0)
            | (_tracks[_unit] == 0 ? C.TrackZero : 0));
        _status = 0;
        _phase = Phase.Idle;
    }
}
