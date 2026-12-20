using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CheckDrive(int length)
    {
        if (length < Hd63463Constants.DriveParameterLength) { Finish(Hd63463Constants.InvalidParameter); return; }
        if (_parameters[Hd63463Constants.DriveParameter] == 0)
        {
            _selected = false;
            Array.Clear(_parameters);
            _status = 0;
            _phase = Phase.Idle;
            return;
        }
        if (!SelectDrive()) return;
        Array.Clear(_parameters);
        _parameters[Hd63463Constants.DriveResultSelection] = (byte)(_unit + 1);
        _parameters[Hd63463Constants.DriveResultSignals] = (byte)(Hd63463Constants.DriveReady
            | (_seekDelays[_unit] == 0 ? Hd63463Constants.DriveSeekComplete : 0)
            | (_tracks[_unit] == 0 ? Hd63463Constants.TrackZero : 0));
        _status = 0;
        _phase = Phase.Idle;
    }
}
