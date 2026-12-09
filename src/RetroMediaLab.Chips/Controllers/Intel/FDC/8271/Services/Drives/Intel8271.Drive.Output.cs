using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private byte _driveOutput;
    /// <summary>Notification des changements de DriveControl, ActiveDrive, Reading ou Writing.</summary>
    public event Action? DriveSignalsChanged;

    private void PublishDriveControl(byte value)
    {
        if (_driveOutput == value)
            return;

        _driveOutput = value;
        NotifyDriveChanged();
    }
    public byte DriveControl => _driveOutput;
    public bool Motor => (_driveOutput & C.OutputLoadHead) != 0;
    public bool Reading => _phase is Phase.Read or Phase.Id or Phase.Verify or Phase.Scan or Phase.ScanTail;
    public bool Writing => _phase is Phase.Write or Phase.Format;

    private void SetDriveOutput(byte value)
    {
        byte old = _driveOutput;

        BeginTransition();

        try
        {
            if ((value & C.Drive1Select) != 0)
                SetActiveDrive(1);
            else if ((value & C.Drive0Select) != 0)
                SetActiveDrive(0);

            bool stepRising =
                (old & C.OutputStep) == 0 &&
                (value & C.OutputStep) != 0;

            bool selected =
                (value & C.DriveSelectMask) != 0;

            if (stepRising && selected)
            {
                MovePhysicalTrack(
                    (value & C.OutputDirection) != 0
                        ? 1
                        : -1);
            }

            PublishDriveControl(value);
        }
        finally
        {
            EndTransition();
        }
    }

    private void UnloadHead() =>
        PublishDriveControl((byte)(_driveOutput & ~(C.OutputLoadHead | C.DriveSelectMask | C.OutputWriteEnable | C.OutputStep | C.OutputDirection | C.OutputLowCurrent)));
}
