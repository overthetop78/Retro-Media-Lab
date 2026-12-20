using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _drive;

    private void SetActiveDrive(int value)
    {
        if (_drive == value)
            return;

        _drive = value;
        NotifyDriveChanged();
    }
    public int ActiveDrive => _drive;

    private void SelectCommandDrive()
    {
        var select = _drive == 0 ? Intel8271Constants.Drive0Select : Intel8271Constants.Drive1Select;
        if ((_driveOutput & Intel8271Constants.DriveSelectMask) != select)
            PublishDriveControl((byte)((_driveOutput & Intel8271Constants.OptionalOutput) | select));
    }
}
