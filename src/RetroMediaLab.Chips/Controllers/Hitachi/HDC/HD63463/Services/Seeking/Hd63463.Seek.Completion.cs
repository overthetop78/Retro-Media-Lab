using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly int[] _seekDelays = new int[C.UnitCount];

    private byte _validUnits;

    private byte _completedSeeks;

    private void FinishPositioning()
    {
        if (Image is not { } image) { Finish(C.NotReady); return; }
        if (_cylinder >= image.Cylinders) { Finish(C.SeekNotComplete); return; }
        if (_tracks[_unit] != _cylinder) _seeks[_unit]++;
        _tracks[_unit] = _cylinder;
        _driveSignals?.Invoke(_unit)?.Seek(_cylinder, 0, 0);
        Array.Clear(_parameters);
        _parameters[C.DriveResultSelection] = (byte)(_unit + 1);
        _phase = Phase.Idle;
        _status = (byte)(C.ParameterReject | (_command == Command.Seek ? C.CommandEnd : 0));
        if (ParallelSeek) _seekDelays[_unit] = SeekSettlingTicks(_unit);
        else
        {
            _validUnits |= UnitBit(_unit);
            _status |= C.SeekEnd;
        }
        _parameters[C.SeekResultUnits] = _validUnits;
        _activity = Math.Max(1, _clock / C.MillisecondsPerSecond * C.ActivityMilliseconds);
        UpdateInterrupt();
    }

    private void DriveSeekCompleted(int unit)
    {
        if (_disk(unit) is null)
        {
            _validUnits &= (byte)~UnitBit(unit);
            if (_polling) EndPolling(unit, C.NotReady);
            return;
        }
        _validUnits |= UnitBit(unit);
        _completedSeeks |= UnitBit(unit);
        if (_polling) EndPolling(unit);
    }
}
