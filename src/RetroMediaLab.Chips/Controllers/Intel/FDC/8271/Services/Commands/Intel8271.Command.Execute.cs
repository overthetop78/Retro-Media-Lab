using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void BeginCommand()
    {
        switch (_command)
        {
            case C.DriveStatus:
                Array.Clear(_notReadyLatched);
                Complete(DriveInputs(), false); return;
            case C.Specify:
                Specify();
                SetStatus(0);
                return;
            case C.WriteSpecial:
                WriteSpecial(_parameters[0], _parameters[1]);
                SetStatus(0);
                return;
            case C.ReadSpecial:
                Complete(ReadSpecial(_parameters[0]), false);
                return;
        }
        SelectCommandDrive();
        if (!CheckDrive()) return;
        _remaining = _command is C.ReadSingle or C.ReadIncludingDeletedSingle or C.WriteSingle or C.WriteDeletedSingle or C.VerifySingle ? 1 : (_parameters[2] & 31) == 0 ? 32 : _parameters[2] & 31;
        _sectorSize = _command is C.ReadSingle or C.ReadIncludingDeletedSingle or C.WriteSingle or C.WriteDeletedSingle or C.VerifySingle ? 128 : 128 << (_parameters[2] >> 5);
        _sector = _command == C.ReadId ? 0 : _parameters[1];
        if (_command is C.ScanData or C.ScanIncludingDeleted) BeginScan();
        BeginPositioning();
    }

    private void Positioned()
    {
        if (!CheckDrive()) return;
        if (_command == C.Seek) { Complete(0); return; }
        if (_command == C.Format) StartSerialFormat();
        else StartSerialRead();
    }
}
