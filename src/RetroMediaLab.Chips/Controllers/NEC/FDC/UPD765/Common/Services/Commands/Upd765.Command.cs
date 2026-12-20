using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
{
    private bool _drivePreparationWaiting;

    private static int CommandLength(Upd765Command command) => command switch
    {
        Upd765Command.Specify or Upd765Command.Seek => Upd765Constants.SpecifyCommandBytes,
        Upd765Command.SenseDriveStatus or Upd765Command.Recalibrate or Upd765Command.ReadId => Upd765Constants.DriveCommandBytes,
        Upd765Command.ReadData or Upd765Command.WriteData or Upd765Command.ReadTrack
            or Upd765Command.ReadDeleted or Upd765Command.WriteDeleted or Upd765Command.ScanEqual
            or Upd765Command.ScanLowEqual or Upd765Command.ScanHighEqual => Upd765Constants.CommandBytes,
        Upd765Command.FormatTrack => Upd765Constants.FormatCommandBytes,
        _ => Upd765Constants.SingleCommandBytes
    };

    private void ExecuteCommand()
    {
        var generation = _generation;
        if (_drives.BusyMask != 0 && _command is not (Upd765Command.Seek or Upd765Command.Recalibrate
            or Upd765Command.SenseInterrupt or Upd765Command.SenseDriveStatus))
        { Result([Upd765Constants.InvalidCommand]); return; }
        switch (_command)
        {
            case Upd765Command.Specify:
                _drives.Specify(_parameters[Upd765Constants.SpecifyRatesParameter], _parameters[Upd765Constants.SpecifyLoadParameter]);
                _phase = Upd765Phase.Idle;
                break;
            case Upd765Command.SenseDriveStatus:
                _phase = Upd765Phase.SenseDrive;
                _drives.SenseDriveStatus(_parameters[Upd765Constants.UnitParameter]);
                break;
            case Upd765Command.SenseInterrupt:
            {
                bool pending = _drives.TrySenseInterrupt(out byte status, out byte cylinder);
                if (generation != _generation || _resetAsserted) return;
                if (pending) Result([status, cylinder]);
                else Result([Upd765Constants.InvalidCommand]);
                break;
            }
            case Upd765Command.Seek:
                ExecuteSeek(recalibrate: false);
                break;
            case Upd765Command.Recalibrate:
                ExecuteSeek(recalibrate: true);
                break;
            case Upd765Command.Version:
                Result([_model == Upd765Model.Upd765A ? Upd765Constants.InvalidCommand : Upd765Constants.VersionB]);
                break;
            case Upd765Command.ReadId:
            case Upd765Command.ReadTrack:
            case Upd765Command.FormatTrack:
            case Upd765Command.ReadData:
            case Upd765Command.ReadDeleted:
            case Upd765Command.WriteData:
            case Upd765Command.WriteDeleted:
            case Upd765Command.ScanEqual:
            case Upd765Command.ScanLowEqual:
            case Upd765Command.ScanHighEqual:
                BeginDataCommand();
                break;
            default:
                Result([Upd765Constants.InvalidCommand]);
                break;
        }
        if (_generation != generation || _resetAsserted) return;
        if (_phase == Upd765Phase.Idle) _drives.PollingEnabled = true;
        UpdateInterrupt();
    }

    private void ExecuteSeek(bool recalibrate)
    {
        var generation = _generation;
        var accepted = recalibrate ? _drives.Recalibrate(_parameters[Upd765Constants.UnitParameter])
            : _drives.Seek(_parameters[Upd765Constants.UnitParameter], _parameters[Upd765Constants.SeekCylinderParameter]);
        if (_generation != generation || _resetAsserted) return;
        if (!accepted) { Result([Upd765Constants.InvalidCommand]); return; }
        // AN10 p. 7: HDL becomes inactive during Seek. A later data command
        // must reload the heads, even when the previous HUT has not expired.
        Array.Clear(_loaded);
        Array.Clear(_unload);
        _phase = Upd765Phase.Idle;
        DriveSignalsChanged?.Invoke();
    }

    private void BeginDataCommand()
    {
        _mfmOutput = (_parameters[0] & Upd765Constants.Mfm) != 0;
        _unit = _parameters[Upd765Constants.UnitParameter] & Upd765Constants.UnitMask;
        _head = (_parameters[Upd765Constants.UnitParameter] & Upd765Constants.HeadMask) == 0 ? 0 : 1;
        _cylinder = _command == Upd765Command.ReadId || Formatting ? _drives.PresentCylinder(_unit) : _parameters[Upd765Constants.CylinderParameter];
        _logicalHead = _command == Upd765Command.ReadId || Formatting ? (byte)_head : _parameters[Upd765Constants.HeadParameter];
        _record = _command == Upd765Command.ReadId || Formatting ? (byte)0 : _parameters[Upd765Constants.RecordParameter];
        _size = Formatting ? _parameters[Upd765Constants.FormatSizeParameter] : _command == Upd765Command.ReadId ? (byte)0 : _parameters[Upd765Constants.SizeParameter];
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
        if (_command != Upd765Command.ReadId && _size > Upd765Constants.MaximumSizeCode)
        { FinishData(Upd765Constants.NoData); return; }
        if (Formatting && _parameters[Upd765Constants.FormatCountParameter] == 0) { FinishData(Upd765Constants.NoData); return; }
        _unload[_unit] = 0;
        _phase = Upd765Phase.DrivePrepare;
        _drivePreparationWaiting = _drives.SignalsBusy;
        _delay = _drivePreparationWaiting ? _drives.NextSignalTicks : Upd765Constants.FaultResetClocks;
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
            FinishData(status: Upd765Constants.Abnormal | Upd765Constants.NotReady);
            return;
        }
        if (WriteCommand)
        {
            byte pins = _statusPins(_unit);
            if (generation != _generation || _resetAsserted) return;
            if ((pins & Upd765Constants.WriteProtectedPin) != 0)
            {
                FinishData(Upd765Constants.WriteProtected);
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
            _delay = _drivePreparationWaiting ? _drives.NextSignalTicks : Upd765Constants.FaultResetClocks;
            if (!_drivePreparationWaiting) StartFaultReset();
            return;
        }
        var generation = _generation;
        SetFaultReset(false);
        if (_generation != generation || _resetAsserted) return;
        byte pins = _statusPins(_unit);
        if (generation != _generation || _resetAsserted) return;
        if ((pins & Upd765Constants.FaultPin) != 0)
        { FinishData(status: Upd765Constants.Abnormal | Upd765Constants.EquipmentCheck); return; }
        if (_loaded[_unit]) SearchSector();
        else
        {
            _loaded[_unit] = true;
            _phase = Upd765Phase.HeadLoad;
            _delay = Math.Max(1, _drives.HeadLoadTicks);
        }
    }

    private void FinishData(byte error = 0, byte detail = 0, byte status = 0)
    {
        var code = (byte)(_unit | (_head == 0 ? 0 : Upd765Constants.HeadMask) | status
            | (error != 0 || (detail & ~Upd765Constants.ScanEqualHit) != 0 ? Upd765Constants.Abnormal : 0));
        var generation = _generation;
        SetFaultReset(false);
        if (generation != _generation || _resetAsserted) return;
        _writer.SetGate(false);
        if (generation != _generation || _resetAsserted) return;
        _writePhase = Upd765WritePhase.Idle;
        _writeGapCells = 0;
        _unload[_unit] = _drives.HeadUnloadTicks;
        _drives.PollingEnabled = true;
        Result([code, error, detail, _cylinder, _logicalHead, _record, _size], interrupt: true);
    }
}
