using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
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
    public bool Motor => (_driveOutput & Intel8271Constants.OutputLoadHead) != 0;
    public bool Reading => _phase is Phase.Read or Phase.Id or Phase.Verify or Phase.Scan or Phase.ScanTail;
    public bool Writing => _phase is Phase.Write or Phase.Format;

    private void SetDriveOutput(byte value)
    {
        byte old = _driveOutput;

        BeginTransition();

        try
        {
            if ((value & Intel8271Constants.Drive1Select) != 0)
                SetActiveDrive(1);
            else if ((value & Intel8271Constants.Drive0Select) != 0)
                SetActiveDrive(0);

            bool stepRising =
                (old & Intel8271Constants.OutputStep) == 0 &&
                (value & Intel8271Constants.OutputStep) != 0;

            bool selected =
                (value & Intel8271Constants.DriveSelectMask) != 0;

            if (stepRising && selected)
            {
                MovePhysicalTrack(
                    (value & Intel8271Constants.OutputDirection) != 0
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
        PublishDriveControl((byte)(_driveOutput & ~(Intel8271Constants.OutputLoadHead | Intel8271Constants.DriveSelectMask | Intel8271Constants.OutputWriteEnable | Intel8271Constants.OutputStep | Intel8271Constants.OutputDirection | Intel8271Constants.OutputLowCurrent)));
}
