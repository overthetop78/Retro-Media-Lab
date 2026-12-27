namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public void Execute(int microseconds)
    {
        if (microseconds <= 0)
            return;
        StartPendingCommand();
        if (!_state.CommandActive && _state.IntbackPhase == SmpcIntbackPhase.Idle)
        {
            _state.ElapsedMicroseconds += microseconds;
            _state.Rtc.Microseconds += microseconds;
            if (_state.Rtc.Microseconds >= MicrosecondsPerSecond)
                AdvanceRtc(0);
            return;
        }
        while (microseconds > 0)
        {
            int available = microseconds;
            if (_state.IntbackPhase != SmpcIntbackPhase.Idle)
                available = Math.Min(available, IntbackMaximumMicroseconds - _state.IntbackElapsed);
            if (_intbackWaitForLine && _state.CollectionScheduled >= 0)
            {
                long wait = _state.CollectionScheduled - _state.ElapsedMicroseconds;
                if (wait <= available)
                {
                    int elapsedWait = (int)Math.Max(0, wait);
                    AdvanceTime(elapsedWait);
                    microseconds -= elapsedWait;
                    if (_intbackWaitForLine)
                        StartPeripheralCollection();
                    else
                        StartPendingCommand();
                    continue;
                }
            }
            if (!_state.CommandActive || _intbackWaitForLine)
            {
                AdvanceTime(available);
                microseconds -= available;
                StartPendingCommand();
                continue;
            }
            int elapsed = Math.Min(available, _state.Timing);
            AdvanceTime(elapsed);
            microseconds -= elapsed;
            if (!_state.CommandActive)
            {
                StartPendingCommand();
                continue;
            }
            _state.Timing -= elapsed;
            if (_state.Timing != 0)
                continue;
            if (!_state.CommandPublished)
            {
                _state.CommandPublished = true;
                _state.Output[CommandOutputIndex] = _state.ActiveCommand;
                _state.Timing = CommandDuration() - CommandLeadMicroseconds;
            }
            else
                ExecuteCommand();
        }
    }

    private void AdvanceTime(int microseconds)
    {
        _state.ElapsedMicroseconds += microseconds;
        AdvanceRtc(microseconds);
        if (_state.IntbackPhase != SmpcIntbackPhase.Idle)
        {
            if (microseconds >= IntbackMaximumMicroseconds - _state.IntbackElapsed)
                EndIntback();
            else
                _state.IntbackElapsed += microseconds;
        }
    }

    private void AdvanceRtc(int microseconds)
    {
        _state.Rtc.Microseconds += microseconds;
        while (_state.Rtc.Microseconds >= MicrosecondsPerSecond)
        {
            IncrementRtcTime();
            _state.Rtc.Microseconds -= MicrosecondsPerSecond;
        }
    }

    private int CommandDuration() => (SmpcCommand)_state.ActiveCommand switch
    {
        SmpcCommand.SystemReset or SmpcCommand.Clock352 or SmpcCommand.Clock320 => SystemCommandMicroseconds,
        SmpcCommand.CdOn or SmpcCommand.CdOff => CdCommandMicroseconds,
        SmpcCommand.SetTime => SetTimeCommandMicroseconds,
        SmpcCommand.SetSmem => SmemCommandMicroseconds,
        SmpcCommand.Intback => StatusCommandMicroseconds,
        _ => StandardCommandMicroseconds
    };

    private void SetTiming()
    {
        _state.Timing = CommandLeadMicroseconds;
        _state.StatusFlag = StatusFlagSetMask;
        _intbackWaitForLine = _state.IntbackPhase == SmpcIntbackPhase.WaitingForVBlankOut;
        _state.CollectionScheduled = -1;
        if (_intbackWaitForLine && _state.CollectionKnown && _state.VideoPeriod > 0
            && (_state.CommandInputs[IntbackPeripheralInputIndex] & IntbackOptimizationDisableMask) == 0)
        {
            long target = _state.LastVBlankIn + _state.VideoPeriod
                - _state.CollectionDuration - IntbackOptimizationMarginMicroseconds;
            if (target > _state.ElapsedMicroseconds)
                _state.CollectionScheduled = target;
        }
    }

    private void StartPeripheralCollection()
    {
        _state.CollectionStart = _state.ElapsedMicroseconds;
        _state.CollectionScheduled = -1;
        LatchPeripherals();
        _intbackWaitForLine = false;
        _state.IntbackPhase = SmpcIntbackPhase.PeripheralTransfer;
    }

    public void NotifyVBlankOut()
    {
        if (_intbackWaitForLine && (_state.CollectionScheduled < 0
            || _state.ElapsedMicroseconds >= _state.CollectionScheduled))
            StartPeripheralCollection();
    }

    public void NotifyVBlankIn()
    {
        if (_state.LastVBlankIn >= 0)
            _state.VideoPeriod = _state.ElapsedMicroseconds - _state.LastVBlankIn;
        _state.LastVBlankIn = _state.ElapsedMicroseconds;
        UpdateResetButton();
    }
}
