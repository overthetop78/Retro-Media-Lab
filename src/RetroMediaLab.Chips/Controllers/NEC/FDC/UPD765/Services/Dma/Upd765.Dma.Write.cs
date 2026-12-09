using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public void WriteDma(byte value)
    {
        if (_resetAsserted ||
            PowerClockStopped ||
            _drives.NonDma)
        {
            return;
        }

        uint generation = _generation;

        AcknowledgeDma();

        if (generation != _generation ||
            _resetAsserted)
        {
            return;
        }

        ConsumeWrite(value);
    }
}
