using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    public byte ReadMainStatus()
    {
        if (_resetAsserted) return 0;
        var status = _drives.BusyMask;
        if (_phase != Upd765Phase.Idle) status |= C.ControllerBusy;
        if (_phase == Upd765Phase.Idle || _phase is Upd765Phase.Command or Upd765Phase.Result && _delay == 0)
            status |= C.RequestForMaster;
        if (_phase == Upd765Phase.Result) status |= C.DataToHost;
        if (Active && _drives.NonDma) status |= C.NonDmaExecution;
        if (_phase == Upd765Phase.Reading) status |= C.DataToHost;
        if (_phase is Upd765Phase.Reading or Upd765Phase.Writing && _request && _drives.NonDma)
            status |= C.RequestForMaster;
        return status;
    }
}
