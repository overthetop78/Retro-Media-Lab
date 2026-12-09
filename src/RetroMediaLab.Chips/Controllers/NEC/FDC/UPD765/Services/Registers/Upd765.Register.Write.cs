using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public void WriteFifo(byte value)
    {
        if (_resetAsserted || PowerClockStopped) return;
        if (_phase == Upd765Phase.Writing && _drives.NonDma) { ConsumeWrite(value); return; }
        if (_phase is not (Upd765Phase.Idle or Upd765Phase.Command) || _delay != 0) return;
        if (_phase == Upd765Phase.Idle)
        {
            var generation = _generation;
            _drives.PollingEnabled = false;
            if (_generation != generation || _resetAsserted) return;
            _parameterCount = 0;
            _command = (Upd765Command)(value & C.CommandMask);
            _expected = CommandLength(_command);
            _resultInterrupt = false;
        }
        _parameters[_parameterCount++] = value;
        _phase = Upd765Phase.Command;
        _delay = _registerTicks;
        UpdateInterrupt();
    }
}
