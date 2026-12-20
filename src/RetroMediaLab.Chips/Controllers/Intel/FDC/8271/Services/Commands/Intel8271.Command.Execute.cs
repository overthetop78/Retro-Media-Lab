using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void BeginCommand()
    {
        switch (_command)
        {
            case Intel8271Constants.DriveStatus:
                Array.Clear(_notReadyLatched);
                Complete(DriveInputs(), false); return;
            case Intel8271Constants.Specify:
                Specify();
                SetStatus(0);
                return;
            case Intel8271Constants.WriteSpecial:
                WriteSpecial(_parameters[0], _parameters[1]);
                SetStatus(0);
                return;
            case Intel8271Constants.ReadSpecial:
                Complete(ReadSpecial(_parameters[0]), false);
                return;
        }
        SelectCommandDrive();
        if (!CheckDrive()) return;
        _remaining = _command is Intel8271Constants.ReadSingle or Intel8271Constants.ReadIncludingDeletedSingle or Intel8271Constants.WriteSingle or Intel8271Constants.WriteDeletedSingle or Intel8271Constants.VerifySingle ? 1 : (_parameters[2] & 31) == 0 ? 32 : _parameters[2] & 31;
        _sectorSize = _command is Intel8271Constants.ReadSingle or Intel8271Constants.ReadIncludingDeletedSingle or Intel8271Constants.WriteSingle or Intel8271Constants.WriteDeletedSingle or Intel8271Constants.VerifySingle ? 128 : 128 << (_parameters[2] >> 5);
        _sector = _command == Intel8271Constants.ReadId ? 0 : _parameters[1];
        if (_command is Intel8271Constants.ScanData or Intel8271Constants.ScanIncludingDeleted) BeginScan();
        BeginPositioning();
    }

    private void Positioned()
    {
        if (!CheckDrive()) return;
        if (_command == Intel8271Constants.Seek) { Complete(0); return; }
        if (_command == Intel8271Constants.Format) StartSerialFormat();
        else StartSerialRead();
    }
}
