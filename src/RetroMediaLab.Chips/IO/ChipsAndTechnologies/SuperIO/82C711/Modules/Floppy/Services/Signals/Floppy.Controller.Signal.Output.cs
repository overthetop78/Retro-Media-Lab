using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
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
        && !(_serialPhase == FloppyControllerSerialPhase.SearchId && _indexSkipClocks > 0)
        && _syncGapCells == 0 && _serialPhase is FloppyControllerSerialPhase.SearchId or FloppyControllerSerialPhase.Id
            or FloppyControllerSerialPhase.SearchData or FloppyControllerSerialPhase.Data or FloppyControllerSerialPhase.Crc;
    public bool LowCurrent => Active && _cylinder >= FloppyConstants.LowCurrentCylinder;
    public bool HeadLoaded => _loaded[_unit];
    public bool WriteEnable => _writer.WriteEnable;
    public bool WriteData => _writer.WriteData;
    public bool Active => _phase is FloppyControllerPhase.DrivePrepare or FloppyControllerPhase.HeadLoad or FloppyControllerPhase.SearchId or FloppyControllerPhase.Reading
        or FloppyControllerPhase.Writing or FloppyControllerPhase.DataEnd or FloppyControllerPhase.FormatLead or FloppyControllerPhase.FormatGap or FloppyControllerPhase.FormatTail;
    public bool Writing => Active && WriteCommand;
    public bool Reading => Active && !WriteCommand;
}
