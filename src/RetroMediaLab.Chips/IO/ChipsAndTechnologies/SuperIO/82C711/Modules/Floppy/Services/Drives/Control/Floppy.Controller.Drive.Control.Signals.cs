using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerDriveControl
{
    private FloppyControllerDrivePhase _signalPhase;
    private long _signalDelay;
    private long _timeUnits;
    private int _signalUnit;
    private int _signalHead;
    private bool _seekMode;
    private bool _stepHigh;
    private bool _direction;
    private bool _sensePending;
    private byte _senseUnitHead;
    private byte _senseStatus;

    public Action? OutputsChanged { get; set; }
    public bool SignalsBusy => _signalPhase != FloppyControllerDrivePhase.Idle;
    public int SelectedUnit => _signalUnit;
    public int SelectedHead => _signalHead;
    public bool SeekMode => _seekMode;
    public bool Step => _stepHigh;
    public bool Direction => _direction;
    public long ControllerClocks => _timeUnits / _boardClock;
    public long NextSignalTicks => SignalsBusy ? ToBoardTicks(_signalDelay) : long.MaxValue;

    private long ToBoardTicks(long units) => units == long.MaxValue ? long.MaxValue
        : Math.Max(1, (units + _controllerClock - 1) / _controllerClock);
    private long PreparationUnits => (long)FloppyConstants.SeekPreparationClocks * _boardClock;
    private long NextEventUnits
    {
        get
        {
            long next = Polling ? _pollClockUnits : long.MaxValue;
            if (SignalsBusy)
            {
                next = Math.Min(next, _signalDelay);
                if (!ReadyScanBusy) return next;
            }
            if (_seekingMask == 0) return next;
            long preparation = PreparationUnits;
            for (int unit = 0; unit < FloppyConstants.DriveCount; unit++)
            {
                if (!_seeking[unit]) continue;
                long delay = _delay[unit] - preparation;
                if (delay <= 0) return 0;
                if (delay < next) next = delay;
            }
            return next;
        }
    }

    private void ResetDriveSignals()
    {
        var changed = SignalsBusy || _signalUnit != 0 || _signalHead != 0 || _seekMode || _stepHigh || _direction;
        _signalPhase = FloppyControllerDrivePhase.Idle;
        _pollPending = _pollAfterReset = false;
        _sensePending = false;
        _senseStatus = _senseUnitHead = 0;
        _signalDelay = 0;
        _signalUnit = _signalHead = 0;
        _seekMode = _stepHigh = _direction = false;
        if (changed) OutputsChanged?.Invoke();
    }

    private void ScheduleSignal(FloppyControllerDrivePhase phase, int clocks)
    {
        _signalPhase = phase;
        _signalDelay = (long)clocks * _boardClock;
    }

    private void StartDueDrive()
    {
        if (_sensePending)
        {
            _sensePending = false;
            _signalUnit = _senseUnitHead & FloppyConstants.UnitMask;
            _signalHead = (_senseUnitHead & FloppyConstants.HeadMask) == 0 ? 0 : 1;
            _senseStatus = _senseUnitHead;
            _seekMode = false;
            ScheduleSignal(FloppyControllerDrivePhase.SenseRead, SenseSampleClocks);
            OutputsChanged?.Invoke();
            return;
        }
        var selected = -1;
        var earliest = long.MaxValue;
        for (var unit = 0; unit < FloppyConstants.DriveCount; unit++)
            if (_seeking[unit] && _delay[unit] <= PreparationUnits && _delay[unit] < earliest)
            { selected = unit; earliest = _delay[unit]; }
        if (selected < 0)
        {
            if (_pollPending && Polling) BeginReadyScan();
            return;
        }
        _signalUnit = selected;
        _signalHead = (_heads[selected] & FloppyConstants.HeadMask) == 0 ? 0 : 1;
        ScheduleSignal(FloppyControllerDrivePhase.Select, FloppyConstants.UnitSelectSetupClocks);
        OutputsChanged?.Invoke();
    }

    private void NextDriveSignal()
    {
        var generation = _resetGeneration;
        switch (_signalPhase)
        {
            case FloppyControllerDrivePhase.PollHold:
                NextPollUnit();
                break;
            case FloppyControllerDrivePhase.PollReady:
                SamplePollUnit();
                break;
            case FloppyControllerDrivePhase.Select:
                _seekMode = true;
                ScheduleSignal(FloppyControllerDrivePhase.Seek, FloppyConstants.SeekDirectionSetupClocks);
                OutputsChanged?.Invoke();
                break;
            case FloppyControllerDrivePhase.Seek:
                _direction = !_recalibrating[_signalUnit] && _targets[_signalUnit] > _cylinders[_signalUnit];
                ScheduleSignal(FloppyControllerDrivePhase.Direction, FloppyConstants.DirectionStepSetupClocks);
                OutputsChanged?.Invoke();
                break;
            case FloppyControllerDrivePhase.Direction:
                _stepHigh = true;
                ScheduleSignal(FloppyControllerDrivePhase.Step, FloppyConstants.StepPulseClocks);
                OutputsChanged?.Invoke();
                if (generation == _resetGeneration) StepDrive(_signalUnit);
                break;
            case FloppyControllerDrivePhase.Step:
                _stepHigh = false;
                ScheduleSignal(FloppyControllerDrivePhase.Hold, FloppyConstants.DirectionHoldClocks);
                OutputsChanged?.Invoke();
                break;
            case FloppyControllerDrivePhase.Hold:
                _seekMode = false;
                _direction = false;
                ScheduleSignal(FloppyControllerDrivePhase.Release, FloppyConstants.UnitSelectHoldClocks);
                OutputsChanged?.Invoke();
                break;
            case FloppyControllerDrivePhase.SenseRead:
            {
                byte pins = _statusPins(_signalUnit);
                if (generation != _resetGeneration) return;
                _senseStatus |= (byte)(pins & (FloppyConstants.FaultPin | FloppyConstants.WriteProtectedPin | FloppyConstants.ReadyPin));
                _seekMode = true;
                ScheduleSignal(FloppyControllerDrivePhase.SenseTrackZero, SenseSampleClocks);
                OutputsChanged?.Invoke();
                break;
            }
            case FloppyControllerDrivePhase.SenseTrackZero:
            {
                byte pins = _statusPins(_signalUnit);
                if (generation != _resetGeneration) return;
                _senseStatus |= (byte)(pins & FloppyConstants.TrackZeroPin);
                ScheduleSignal(FloppyControllerDrivePhase.SenseTwoSided, SenseSampleClocks);
                break;
            }
            case FloppyControllerDrivePhase.SenseTwoSided:
            {
                byte pins = _statusPins(_signalUnit);
                if (generation != _resetGeneration) return;
                _senseStatus |= (byte)(pins & FloppyConstants.TwoSidedPin);
                _seekMode = false;
                _signalPhase = FloppyControllerDrivePhase.Idle;
                _signalDelay = 0;
                OutputsChanged?.Invoke();
                if (generation == _resetGeneration) DriveStatusCompleted?.Invoke(_senseStatus);
                break;
            }
            case FloppyControllerDrivePhase.Release:
                _signalPhase = FloppyControllerDrivePhase.Idle;
                _signalDelay = 0;
                OutputsChanged?.Invoke();
                if (generation == _resetGeneration) StartDueDrive();
                break;
        }
    }
}
