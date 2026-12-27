using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly int[] _seekDelays = new int[Hd63463Constants.UnitCount];

    private readonly IDiskSectors?[] _seekImages = new IDiskSectors?[Hd63463Constants.UnitCount];

    private byte _validUnits;

    private byte _completedSeeks;

    private void FinishPositioning()
    {
        if (Image is not { } image) { Finish(Hd63463Constants.NotReady); return; }
        if (_cylinder >= image.Cylinders) { Finish(Hd63463Constants.SeekNotComplete); return; }
        if (_tracks[_unit] != _cylinder) _seeks[_unit]++;
        _tracks[_unit] = _cylinder;
        _driveSignals?.Invoke(_unit)?.Seek(_cylinder, 0, 0);
        Array.Clear(_parameters);
        _parameters[Hd63463Constants.DriveResultSelection] = (byte)(_unit + 1);
        _phase = Phase.Idle;
        _status = (byte)(Hd63463Constants.ParameterReject | (_command == Command.Seek ? Hd63463Constants.CommandEnd : 0));
        if (ParallelSeek)
        {
            _seekDelays[_unit] = SeekSettlingTicks(_unit);
            _seekImages[_unit] = image;
        }
        else
        {
            _validUnits |= UnitBit(_unit);
            _status |= Hd63463Constants.SeekEnd;
        }
        _parameters[Hd63463Constants.SeekResultUnits] = _validUnits;
        _activity = Math.Max(1, _clock / Hd63463Constants.MillisecondsPerSecond * Hd63463Constants.ActivityMilliseconds);
        UpdateInterrupt();
    }

    private void DriveSeekCompleted(int unit)
    {
        var image = _disk(unit);
        var seekImage = _seekImages[unit];
        _seekImages[unit] = null;
        if (image is null || !ReferenceEquals(seekImage, image))
        {
            _validUnits &= (byte)~UnitBit(unit);
            if (_polling) EndPolling(unit, Hd63463Constants.NotReady);
            return;
        }
        _validUnits |= UnitBit(unit);
        _completedSeeks |= UnitBit(unit);
        if (_polling) EndPolling(unit);
    }
}
