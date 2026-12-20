using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public Action? DriveSignalsChanged { get; set; }
    public bool SeekMode => _drives.SeekMode;
    public bool Step => _drives.Step;
    public bool Direction => _drives.Direction;
    public bool FaultResetStep => SeekMode ? Step : FaultReset;
    public bool LowCurrentDirection => SeekMode ? Direction : LowCurrent;
    public Action<bool>? FaultResetChanged { get; set; }
    public bool FaultReset => _faultReset;
    public Action<bool>? InterruptChanged { get; set; }
    public Action<bool>? DataRequestChanged { get; set; }
    public Action<ulong, bool>? WriteDataChanged { get; set; }
    public Action<ulong, bool>? WriteEnableChanged { get; set; }
    public bool Irq => _irq;
    public bool Drq => !_resetAsserted && !_drives.NonDma && (_stickyDrq || _request && !_dmaSuppressed);
    public int Unit => _drives.SignalsBusy ? _drives.SelectedUnit : _unit;
    public int Head => _drives.SignalsBusy ? _drives.SelectedHead : _head;
    public bool Mfm => _mfmOutput;
    public bool Sync => !_resetAsserted && Active && !Formatting && HeadLoaded && !_writer.Gate
        && !(_serialPhase == Upd765SerialPhase.SearchId && _indexSkipClocks > 0)
        && _syncGapCells == 0 && _serialPhase is Upd765SerialPhase.SearchId or Upd765SerialPhase.Id
            or Upd765SerialPhase.SearchData or Upd765SerialPhase.Data or Upd765SerialPhase.Crc;
    public bool LowCurrent => Active && _cylinder >= Upd765Constants.LowCurrentCylinder;
    public bool HeadLoaded => _loaded[_unit];
    public bool WriteEnable => _writer.WriteEnable;
    public bool WriteData => _writer.WriteData;
    public bool Active => _phase is Upd765Phase.DrivePrepare or Upd765Phase.HeadLoad or Upd765Phase.SearchId or Upd765Phase.Reading
        or Upd765Phase.Writing or Upd765Phase.DataEnd or Upd765Phase.FormatLead or Upd765Phase.FormatGap or Upd765Phase.FormatTail;
    public bool Writing => Active && WriteCommand;
    public bool Reading => Active && !WriteCommand;
}
