using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public void SetTerminalCount(bool high)
    {
        if (_resetAsserted || PowerClockStopped) return;
        if (high && !_tcPin && Active && !Formatting && _command != Upd765Command.ReadId) _terminalCount = true;
        _tcPin = high;
    }
}
