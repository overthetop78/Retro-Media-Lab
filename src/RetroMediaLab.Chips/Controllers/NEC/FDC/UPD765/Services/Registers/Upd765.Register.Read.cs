using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public byte ReadFifo()
    {
        if (_resetAsserted || PowerClockStopped) return C.OpenBus;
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
        return _drives.NonDma ? ConsumeRead() : C.OpenBus;
    }
}
