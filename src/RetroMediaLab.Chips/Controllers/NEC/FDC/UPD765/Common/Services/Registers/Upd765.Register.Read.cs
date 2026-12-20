using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public byte ReadFifo()
    {
        if (_resetAsserted || PowerClockStopped) return Upd765Constants.OpenBus;
        if (_phase == Upd765Phase.Result && _delay == 0)
        {
            _resultInterrupt = false;
            var result = _results[_resultOffset++];
            if (_resultOffset == _resultCount)
            {
                _phase = Upd765Phase.Idle;
                _drives.PollingEnabled = true;
            }
            else _delay = _registerTicks;
            UpdateInterrupt();
            return result;
        }
        return _drives.NonDma ? ConsumeRead() : Upd765Constants.OpenBus;
    }
}
