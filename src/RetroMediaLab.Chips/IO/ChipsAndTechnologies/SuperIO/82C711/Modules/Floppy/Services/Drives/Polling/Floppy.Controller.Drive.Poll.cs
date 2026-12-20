using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerDriveControl
{
    private bool _pollingEnabled;
    private bool _pollPending;
    private bool _pollAfterReset;
    private int _pollUnit;
    private int _resetReadyReports;
    private long PollScanUnits => (long)((FloppyConstants.DriveCount - 1) * FloppyConstants.ReadyPollUnitClocks + _unitResponseClocks) * _boardClock;
    private bool ReadyScanBusy => _signalPhase is FloppyControllerDrivePhase.PollReady or FloppyControllerDrivePhase.PollHold;
    private bool SeekPreparationDue
    {
        get
        {
            for (var unit = 0; unit < FloppyConstants.DriveCount; unit++)
                if (_seeking[unit] && _delay[unit] <= PreparationUnits) return true;
            return false;
        }
    }
    private int SenseSampleClocks => Math.Max(FloppyConstants.SenseSampleClocks, _unitResponseClocks);

    public bool PollingEnabled
    {
        get => _pollingEnabled;
        set
        {
            _pollingEnabled = value;
            if (value)
            {
                if (_pollPending && !SignalsBusy) StartDueDrive();
                return;
            }
            if (!ReadyScanBusy) return;
            _pollPending = true;
            _signalPhase = FloppyControllerDrivePhase.Idle;
            _signalDelay = 0;
            OutputsChanged?.Invoke();
        }
    }

    private void BeginReadyScan()
    {
        _pollPending = false;
        _pollAfterReset = _resetPolling;
        _pollUnit = 0;
        SelectPollUnit();
    }

    private void SelectPollUnit()
    {
        _signalUnit = _pollUnit;
        _signalHead = 0;
        _seekMode = false;
        ScheduleSignal(FloppyControllerDrivePhase.PollReady, _unitResponseClocks);
        OutputsChanged?.Invoke();
    }

    private void SamplePollUnit()
    {
        var generation = _resetGeneration;
        var unit = _pollUnit;
        var ready = Ready(unit);
        if (generation != _resetGeneration || _signalPhase != FloppyControllerDrivePhase.PollReady) return;
        var changed = ready != _ready[unit];
        _ready[unit] = ready;
        var resetReport = _pollAfterReset && (_resetReadyReports & (1 << unit)) != 0;
        if (_pollAfterReset) _resetReadyReports &= ~(1 << unit);
        if (_pollAfterReset ? resetReport && ready : changed && _specified && PollingEnabled && !_seeking[unit])
            _interrupts.Enqueue(((byte)(unit | FloppyConstants.ReadyChanged | (ready ? 0 : FloppyConstants.NotReady)), _cylinders[unit]));
        UpdateInterrupt();
        if (generation != _resetGeneration || _signalPhase != FloppyControllerDrivePhase.PollReady) return;
        ScheduleSignal(FloppyControllerDrivePhase.PollHold, FloppyConstants.ReadyPollUnitClocks - _unitResponseClocks);
    }

    private void NextPollUnit()
    {
        var generation = _resetGeneration;
        if (++_pollUnit < FloppyConstants.DriveCount) { SelectPollUnit(); return; }
        if (_pollAfterReset) _resetPolling = false;
        _signalPhase = FloppyControllerDrivePhase.Idle;
        _signalDelay = 0;
        OutputsChanged?.Invoke();
        if (generation == _resetGeneration) StartDueDrive();
    }
}
