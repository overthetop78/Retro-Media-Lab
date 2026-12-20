using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public byte ReadMainStatus()
    {
        if (_resetAsserted) return 0;
        var status = _drives.BusyMask;
        if (_phase != Upd765Phase.Idle) status |= Upd765Constants.ControllerBusy;
        if (_phase == Upd765Phase.Idle || _phase is Upd765Phase.Command or Upd765Phase.Result && _delay == 0)
            status |= Upd765Constants.RequestForMaster;
        if (_phase == Upd765Phase.Result) status |= Upd765Constants.DataToHost;
        if (Active && _drives.NonDma) status |= Upd765Constants.NonDmaExecution;
        if (_phase == Upd765Phase.Reading) status |= Upd765Constants.DataToHost;
        if (_phase is Upd765Phase.Reading or Upd765Phase.Writing && _request && _drives.NonDma)
            status |= Upd765Constants.RequestForMaster;
        return status;
    }
}
