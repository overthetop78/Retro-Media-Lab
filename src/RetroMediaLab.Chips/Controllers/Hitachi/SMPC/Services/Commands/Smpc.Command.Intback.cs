namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private void IntbackStatus()
    {
        Span<byte> output = _state.Output;
        output[StatusOutputIndex] = (byte)((_state.Ste != 0 ? RtcInitializedMask : 0) | (_state.ResetDisabled << ResetDisabledShift));

        _state.Rtc.Data.AsSpan().CopyTo(output[RtcOutputOffset..]);

        output[ReservedOutputIndex] = 0;
        output[RegionOutputIndex] = (byte)_state.RegionId;
        output[SystemStatusOutputIndex] = (byte)(SystemStatusFixedBits | (_state.SlaveRunning ? SecondaryRunningMask : 0) | (_state.DotSelect << DotClockShift) | (_state.MasterNmi << MasterNmiShift) |
            (_state.SystemReset << SystemResetShift) | _state.SoundReset);
        output[CdStatusOutputIndex] = (byte)(_state.CdRunning ? CdRunningMask : 0);
        for (int index = 0; index < SmemLength; index++)
            output[SmemOutputOffset + index] = _state.Smem[index];
    }

    private void Intback()
    {
        uint generation = _resetGeneration;
        if (_state.IntbackPhase == SmpcIntbackPhase.StatusPending)
        {
            IntbackStatus();
            bool peripherals = (_state.CommandInputs[IntbackPeripheralInputIndex] & PeripheralEnableMask) != 0;
            _state.Status = (byte)(PeripheralStatusReady | PeripheralModeBitsMask
                | (peripherals ? PeripheralRemainingMask : 0)
                | (_state.ResetButton != 0 ? PeripheralResetButtonMask : 0));
            _state.IntbackPhase = peripherals ? SmpcIntbackPhase.WaitingForContinue : SmpcIntbackPhase.Idle;
        }
        else if (_state.IntbackPhase == SmpcIntbackPhase.PeripheralTransfer)
            IntbackPeripheral();
        else
        {
            _state.CommandActive = false;
            _state.StatusFlag = 0;
            StartPendingCommand();
            return;
        }
        _state.CommandActive = false;
        _state.StatusFlag = (byte)(_state.IntbackPhase == SmpcIntbackPhase.Idle ? 0 : 1);
        _bus.RequestSystemManagerInterrupt();
        if (generation == _resetGeneration)
            StartPendingCommand();
    }

    private void ContinueIntback()
    {
        if (_state.IntbackPhase != SmpcIntbackPhase.WaitingForContinue)
            return;
        bool first = _state.FirstPeripheral != 0;
        _state.IntbackPhase = first ? SmpcIntbackPhase.WaitingForVBlankOut : SmpcIntbackPhase.PeripheralTransfer;
        _state.ActiveCommand = (byte)SmpcCommand.Intback;
        _state.CommandActive = true;
        _state.CommandPublished = false;
        SetTiming();
    }

    private void EndIntback()
    {
        _state.IntbackPhase = SmpcIntbackPhase.Idle;
        _state.IntbackElapsed = 0;
        _intbackWaitForLine = false;
        if (_state.CommandActive && (SmpcCommand)_state.ActiveCommand == SmpcCommand.Intback)
        {
            _state.CommandActive = false;
            _state.Timing = 0;
        }
        _state.StatusFlag = 0;
    }
}
