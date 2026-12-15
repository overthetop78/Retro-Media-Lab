namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public void SetupQuickLoad()
    {
        _state.Command = 0x10;
        _state.ResetDisabled = 0;
    }

    public void Reset()
    {
        Array.Clear(_state.Registers);
        unchecked { _resetGeneration++; }
        _state.IntbackPhase = SmpcIntbackPhase.Idle;
        _state.IntbackElapsed = 0;
        _state.PeripheralPortsLatched = false;
        _state.LastVBlankIn = -1;
        _state.VideoPeriod = 0;
        _state.CollectionStart = -1;
        _state.CollectionScheduled = -1;
        _state.CollectionKnown = false;
        Array.Clear(_state.CommandInputs);
        _state.CommandActive = false;
        _state.HasPendingCommand = false;
        _state.CommandPublished = false;
        _state.ResetButtonFrames = 0;
        _state.ResetButtonNmiSent = false;
        _state.ResetButtonPulse = false;
        _state.SlaveRunning = false;
        _state.CdRunning = true;
        _intbackWaitForLine = false;
        _lastContinueInput = 0;
        Array.Clear(_state.PortDataLatches);
        _state.DotSelect = 0;
        _state.MasterNmi = 0;
        _state.SystemReset = 0;
        _state.SoundReset = 0;
        _state.ResetDisabled = 1;
        _state.ResetButton = 0;
        _state.Intback = 0;
        _state.IntbackInput0 = 0;
        _state.FirstPeripheral = 0;
        _state.Timing = 0;

        _state.Port1.Offset = 0;
        _state.Port1.Size = 0;
        Array.Clear(_state.Port1.Data);
        _state.Port2.Offset = 0;
        _state.Port2.Size = 0;
        Array.Clear(_state.Port2.Data);
    }
    public void ColdReset()
    {
        Array.Clear(_state.Smem);
        ColdResetRtc.CopyTo(_state.Rtc.Data);
        _state.Rtc.Microseconds = 0;
        _state.Rtc.Valid = false;
        _state.Ste = 0;
        Reset();
    }
}
