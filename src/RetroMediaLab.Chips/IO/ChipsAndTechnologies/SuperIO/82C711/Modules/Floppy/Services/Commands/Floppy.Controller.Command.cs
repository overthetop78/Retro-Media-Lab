using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private bool _drivePreparationWaiting;

    private static int CommandLength(FloppyControllerCommand command) => command switch
    {
        FloppyControllerCommand.Specify or FloppyControllerCommand.Seek => FloppyConstants.SpecifyCommandBytes,
        FloppyControllerCommand.SenseDriveStatus or FloppyControllerCommand.Recalibrate or FloppyControllerCommand.ReadId => FloppyConstants.DriveCommandBytes,
        FloppyControllerCommand.ReadData or FloppyControllerCommand.WriteData or FloppyControllerCommand.ReadTrack
            or FloppyControllerCommand.ReadDeleted or FloppyControllerCommand.WriteDeleted or FloppyControllerCommand.ScanEqual
            or FloppyControllerCommand.ScanLowEqual or FloppyControllerCommand.ScanHighEqual => FloppyConstants.CommandBytes,
        FloppyControllerCommand.FormatTrack => FloppyConstants.FormatCommandBytes,
        _ => FloppyConstants.SingleCommandBytes
    };

    private void ExecuteCommand()
    {
        var generation = _generation;
        if (_drives.BusyMask != 0 && _command is not (FloppyControllerCommand.Seek or FloppyControllerCommand.Recalibrate
            or FloppyControllerCommand.SenseInterrupt or FloppyControllerCommand.SenseDriveStatus))
        { Result([FloppyConstants.InvalidCommand]); return; }
        switch (_command)
        {
            case FloppyControllerCommand.Specify:
                _drives.Specify(_parameters[FloppyConstants.SpecifyRatesParameter], _parameters[FloppyConstants.SpecifyLoadParameter]);
                _phase = FloppyControllerPhase.Idle;
                break;
            case FloppyControllerCommand.SenseDriveStatus:
                _phase = FloppyControllerPhase.SenseDrive;
                _drives.SenseDriveStatus(_parameters[FloppyConstants.UnitParameter]);
                break;
            case FloppyControllerCommand.SenseInterrupt:
            {
                bool pending = _drives.TrySenseInterrupt(out byte status, out byte cylinder);
                if (generation != _generation || _resetAsserted) return;
                if (pending) Result([status, cylinder]);
                else Result([FloppyConstants.InvalidCommand]);
                break;
            }
            case FloppyControllerCommand.Seek:
                ExecuteSeek(recalibrate: false);
                break;
            case FloppyControllerCommand.Recalibrate:
                ExecuteSeek(recalibrate: true);
                break;
            case FloppyControllerCommand.Version:
                Result([_model == FloppyControllerModel.FloppyControllerA ? FloppyConstants.InvalidCommand : FloppyConstants.VersionB]);
                break;
            case FloppyControllerCommand.ReadId:
            case FloppyControllerCommand.ReadTrack:
            case FloppyControllerCommand.FormatTrack:
            case FloppyControllerCommand.ReadData:
            case FloppyControllerCommand.ReadDeleted:
            case FloppyControllerCommand.WriteData:
            case FloppyControllerCommand.WriteDeleted:
            case FloppyControllerCommand.ScanEqual:
            case FloppyControllerCommand.ScanLowEqual:
            case FloppyControllerCommand.ScanHighEqual:
                BeginDataCommand();
                break;
            default:
                Result([FloppyConstants.InvalidCommand]);
                break;
        }
        if (_generation != generation || _resetAsserted) return;
        if (_phase == FloppyControllerPhase.Idle) _drives.PollingEnabled = true;
        UpdateInterrupt();
    }

    private void ExecuteSeek(bool recalibrate)
    {
        var generation = _generation;
        var accepted = recalibrate ? _drives.Recalibrate(_parameters[FloppyConstants.UnitParameter])
            : _drives.Seek(_parameters[FloppyConstants.UnitParameter], _parameters[FloppyConstants.SeekCylinderParameter]);
        if (_generation != generation || _resetAsserted) return;
        if (!accepted) { Result([FloppyConstants.InvalidCommand]); return; }
        // AN10 p. 7: HDL becomes inactive during Seek. A later data command
        // must reload the heads, even when the previous HUT has not expired.
        Array.Clear(_loaded);
        Array.Clear(_unload);
        _phase = FloppyControllerPhase.Idle;
        DriveSignalsChanged?.Invoke();
    }

    private void BeginDataCommand()
    {
        _mfmOutput = (_parameters[0] & FloppyConstants.Mfm) != 0;
        _unit = _parameters[FloppyConstants.UnitParameter] & FloppyConstants.UnitMask;
        _head = (_parameters[FloppyConstants.UnitParameter] & FloppyConstants.HeadMask) == 0 ? 0 : 1;
        _cylinder = _command == FloppyControllerCommand.ReadId || Formatting ? _drives.PresentCylinder(_unit) : _parameters[FloppyConstants.CylinderParameter];
        _logicalHead = _command == FloppyControllerCommand.ReadId || Formatting ? (byte)_head : _parameters[FloppyConstants.HeadParameter];
        _record = _command == FloppyControllerCommand.ReadId || Formatting ? (byte)0 : _parameters[FloppyConstants.RecordParameter];
        _size = Formatting ? _parameters[FloppyConstants.FormatSizeParameter] : _command == FloppyControllerCommand.ReadId ? (byte)0 : _parameters[FloppyConstants.SizeParameter];
        _terminalCount = false;
        _dataError = false;
        _controlMark = false;
        _trackFields = 0;
        _trackStatus1 = _trackStatus2 = 0;
        _offset = _length = 0;
        _hostOffset = 0;
        _hostDataReady = false;
        _stickyDrq = false;
        _drives.PollingEnabled = false;
        if (_command != FloppyControllerCommand.ReadId && _size > FloppyConstants.MaximumSizeCode)
        { FinishData(FloppyConstants.NoData); return; }
        if (Formatting && _parameters[FloppyConstants.FormatCountParameter] == 0) { FinishData(FloppyConstants.NoData); return; }
        _unload[_unit] = 0;
        _phase = FloppyControllerPhase.DrivePrepare;
        _drivePreparationWaiting = _drives.SignalsBusy;
        _delay = _drivePreparationWaiting ? _drives.NextSignalTicks : FloppyConstants.FaultResetClocks;
        if (!_drivePreparationWaiting) StartFaultReset();
    }

    private void StartFaultReset()
    {
        uint generation = _generation;
        DriveSignalsChanged?.Invoke();
        if (generation != _generation || _resetAsserted) return;
        bool ready = Ready();
        if (generation != _generation || _resetAsserted) return;
        if (!ready)
        {
            FinishData(status: FloppyConstants.Abnormal | FloppyConstants.NotReady);
            return;
        }
        if (WriteCommand)
        {
            byte pins = _statusPins(_unit);
            if (generation != _generation || _resetAsserted) return;
            if ((pins & FloppyConstants.WriteProtectedPin) != 0)
            {
                FinishData(FloppyConstants.WriteProtected);
                return;
            }
        }
        SetFaultReset(true);
    }

    private void CompleteDrivePreparation()
    {
        if (_drivePreparationWaiting)
        {
            _drivePreparationWaiting = _drives.SignalsBusy;
            _delay = _drivePreparationWaiting ? _drives.NextSignalTicks : FloppyConstants.FaultResetClocks;
            if (!_drivePreparationWaiting) StartFaultReset();
            return;
        }
        var generation = _generation;
        SetFaultReset(false);
        if (_generation != generation || _resetAsserted) return;
        byte pins = _statusPins(_unit);
        if (generation != _generation || _resetAsserted) return;
        if ((pins & FloppyConstants.FaultPin) != 0)
        { FinishData(status: FloppyConstants.Abnormal | FloppyConstants.EquipmentCheck); return; }
        if (_loaded[_unit]) SearchSector();
        else
        {
            _loaded[_unit] = true;
            _phase = FloppyControllerPhase.HeadLoad;
            _delay = Math.Max(1, _drives.HeadLoadTicks);
        }
    }

    private void FinishData(byte error = 0, byte detail = 0, byte status = 0)
    {
        var code = (byte)(_unit | (_head == 0 ? 0 : FloppyConstants.HeadMask) | status
            | (error != 0 || (detail & ~FloppyConstants.ScanEqualHit) != 0 ? FloppyConstants.Abnormal : 0));
        var generation = _generation;
        SetFaultReset(false);
        if (generation != _generation || _resetAsserted) return;
        _writer.SetGate(false);
        if (generation != _generation || _resetAsserted) return;
        _writePhase = FloppyControllerWritePhase.Idle;
        _writeGapCells = 0;
        _unload[_unit] = _drives.HeadUnloadTicks;
        _drives.PollingEnabled = true;
        Result([code, error, detail, _cylinder, _logicalHead, _record, _size], interrupt: true);
    }
}
