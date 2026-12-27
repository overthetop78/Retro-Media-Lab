namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private void QueueCommand(byte command)
    {
        if (_state.CommandActive || _state.IntbackPhase != SmpcIntbackPhase.Idle)
        {
            _state.PendingCommand = command;
            _state.HasPendingCommand = true;
            return;
        }
        _state.Registers.AsSpan(0, RtcDataLength).CopyTo(_state.CommandInputs);
        _state.Command = command;
        _state.ActiveCommand = command;
        _state.CommandActive = true;
        _state.CommandPublished = false;
        if ((SmpcCommand)command == SmpcCommand.Intback)
        {
            _state.IntbackElapsed = 0;
            _state.IntbackPortModes = (byte)(_state.CommandInputs[IntbackPeripheralInputIndex] >> PeripheralDataShift);
            _state.FirstPeripheral = 1;
            _state.PeripheralPortsLatched = false;
            _state.IntbackPhase = (_state.CommandInputs[IntbackStatusInputIndex] & IntbackStatusRequestMask) != 0
                ? SmpcIntbackPhase.StatusPending
                : (_state.CommandInputs[IntbackPeripheralInputIndex] & PeripheralEnableMask) != 0
                    ? SmpcIntbackPhase.WaitingForVBlankOut : SmpcIntbackPhase.Idle;
        }
        SetTiming();
    }

    private void ExecuteCommand()
    {
        uint generation = _resetGeneration;
        switch ((SmpcCommand)_state.ActiveCommand)
        {
            case SmpcCommand.MshOn: _bus.SetMasterCpuRunning(true); break;
            case SmpcCommand.SshOn: _state.SlaveRunning = true; _bus.SetSecondaryCpuRunning(true); break;
            case SmpcCommand.SshOff: _state.SlaveRunning = false; _bus.SetSecondaryCpuRunning(false); break;
            case SmpcCommand.SoundOn: SetSoundRunning(true); break;
            case SmpcCommand.SoundOff: SetSoundRunning(false); break;
            case SmpcCommand.CdOn: _state.CdRunning = true; _bus.SetCdBlockRunning(true); break;
            case SmpcCommand.CdOff: _state.CdRunning = false; _bus.SetCdBlockRunning(false); break;
            case SmpcCommand.SystemReset: _bus.RequestSystemReset(); break;
            case SmpcCommand.Clock352: ChangeClock352(); break;
            case SmpcCommand.Clock320: ChangeClock320(); break;
            case SmpcCommand.Intback: Intback(); return;
            case SmpcCommand.SetTime: SetTime(); break;
            case SmpcCommand.SetSmem: SetSmem(); break;
            case SmpcCommand.NmiRequest: _bus.RequestMasterNmi(); break;
            case SmpcCommand.ResetEnable: EnableReset(); break;
            case SmpcCommand.ResetDisable: DisableReset(); break;
        }
        if (generation != _resetGeneration)
            return;
        _state.StatusFlag = 0;
        _state.CommandActive = false;
        StartPendingCommand();
    }

    private void StartPendingCommand()
    {
        if (_state.HasPendingCommand && !_state.CommandActive
            && _state.IntbackPhase == SmpcIntbackPhase.Idle)
        {
            byte command = _state.PendingCommand;
            _state.HasPendingCommand = false;
            QueueCommand(command);
        }
    }
}
