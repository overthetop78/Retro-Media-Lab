using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public void WriteFifo(byte value)
    {
        if (_resetAsserted || PowerClockStopped) return;
        if (_phase == Upd765Phase.Writing && _drives.NonDma) { ConsumeWrite(value); return; }
        if (_phase is not (Upd765Phase.Idle or Upd765Phase.Command) || _delay != 0) return;
        if (_phase == Upd765Phase.Idle)
        {
            var generation = _generation;
            // SIS only consumes a queued cause; it does not take the drive interface.
            if ((Upd765Command)(value & Upd765Constants.CommandMask) != Upd765Command.SenseInterrupt)
                _drives.PollingEnabled = false;
            if (_generation != generation || _resetAsserted) return;
            _parameterCount = 0;
            _command = (Upd765Command)(value & Upd765Constants.CommandMask);
            _expected = CommandLength(_command);
            _resultInterrupt = false;
        }
        _parameters[_parameterCount++] = value;
        _phase = Upd765Phase.Command;
        _delay = _registerTicks;
        UpdateInterrupt();
    }
}
