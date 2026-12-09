using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public byte ReadDma()
    {
        if (_resetAsserted ||
            PowerClockStopped ||
            _drives.NonDma)
        {
            return C.OpenBus;
        }

        uint generation = _generation;

        AcknowledgeDma();

        if (generation != _generation ||
            _resetAsserted)
        {
            return C.OpenBus;
        }

        return _phase == Upd765Phase.Result
            ? ReadFifo()
            : ConsumeRead();
    }
}
