using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly int[] _tracks = new int[Hd63463Constants.UnitCount];

    private int _cylinder;

    private void BeginSeek(int length)
    {
        if (length != (_command == Command.Seek ? Hd63463Constants.SeekParameterLength : Hd63463Constants.DriveParameterLength))
        { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!SelectDrive()) return;
        var low = _specification[Hd63463Constants.StepLowParameter];
        if (!ParallelSeek && low == byte.MaxValue) { Finish(Hd63463Constants.InvalidStepRate); return; }
        _cylinder = _command == Command.Recalibrate ? 0 : ParameterWord(Hd63463Constants.CylinderParameter);
        if (_cylinder >= _cylinders[_unit]) { Finish(Hd63463Constants.InvalidCylinder); return; }
        var steps = _command == Command.Recalibrate ? _cylinders[_unit] + Hd63463Constants.RecalibrateExtraPulses
            : Math.Abs(_tracks[_unit] - _cylinder);
        var cycles = StepPulseCycles(low, steps);
        var speed = _speeds[_unit];
        var ticks = speed == 0 ? 1 : (int)Math.Clamp((long)ControllerCycles(cycles) * Hd63463Constants.DefaultSpeedPercent / speed, 1, int.MaxValue);
        if (!ParallelSeek) ticks = (int)Math.Min(int.MaxValue, (long)ticks + SeekSettlingTicks(_unit));
        _validUnits &= (byte)~UnitBit(_unit);
        _completedSeeks &= (byte)~UnitBit(_unit);
        _phase = Phase.Positioning;
        _status |= Hd63463Constants.Busy;
        _delay = ticks;
        UpdateInterrupt();
    }

    private bool ParallelSeek => (_specification[Hd63463Constants.ModeParameter] & Hd63463Constants.ParallelSeek) != 0;
}
