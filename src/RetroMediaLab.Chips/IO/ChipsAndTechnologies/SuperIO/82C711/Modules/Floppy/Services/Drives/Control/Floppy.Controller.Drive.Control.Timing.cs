using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 drive-control section: physical STEP requests, PCN and interrupt causes.</summary>
/// <remarks>The board supplies ST3 input pins and applies STEP to its drives. In particular,
/// resetting the controller does not magically move a physical drive to cylinder zero.</remarks>
internal sealed partial class FloppyControllerDriveControl
    : IFloppyControllerDriveControl
{
    public long NextEventTicks => ToBoardTicks(NextEventUnits);

    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        if (_seekingMask == 0 && !SignalsBusy && !Polling)
        {
            _timeUnits += (long)ticks * _controllerClock;
            return;
        }
        var generation = _resetGeneration;
        if (_seekingMask != 0)
        for (var unit = 0; unit < FloppyConstants.DriveCount; unit++)
            if (_seeking[unit] && !Ready(unit))
            {
                _ready[unit] = false;
                if (SignalsBusy && SelectedUnit == unit) ResetDriveSignals();
                Complete(unit, FloppyConstants.Abnormal | FloppyConstants.NotReady);
                if (_resetGeneration != generation) return;
            }
        var remaining = (long)ticks * _controllerClock;
        while (remaining > 0)
        {
            var polling = Polling;
            var elapsed = Math.Min(remaining, NextEventUnits);
            if (elapsed == long.MaxValue) elapsed = remaining;
            _timeUnits += elapsed;
            remaining -= elapsed;
            if (polling) _pollClockUnits -= elapsed;
            if (_seekingMask != 0)
            for (var unit = 0; unit < FloppyConstants.DriveCount; unit++)
                if (_seeking[unit]) _delay[unit] = Math.Max(0, _delay[unit] - elapsed);
            if (ReadyScanBusy && SeekPreparationDue)
            {
                _pollPending = true;
                _signalPhase = FloppyControllerDrivePhase.Idle;
                _signalDelay = 0;
                StartDueDrive();
            }
            else if (SignalsBusy)
            {
                _signalDelay -= elapsed;
                if (_signalDelay == 0) NextDriveSignal();
            }
            else StartDueDrive();
            if (_resetGeneration != generation) return;
            if (polling && _pollClockUnits <= 0)
            {
                _pollClockUnits += (-_pollClockUnits / PollPeriod + 1) * PollPeriod;
                _pollPending = true;
                if (!SignalsBusy) StartDueDrive();
                if (_resetGeneration != generation) return;
            }
        }
    }
    private long ClockTicks(int milliseconds) => Math.Max(1,
        (long)_boardClock * milliseconds * FloppyConstants.ReferenceClockHz / FloppyConstants.MillisecondsPerSecond / _controllerClock);
}
