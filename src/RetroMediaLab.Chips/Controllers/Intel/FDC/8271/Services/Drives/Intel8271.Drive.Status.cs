using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private bool Ready(int drive) => _readyInputs[drive] ?? false;
    private bool WriteProtected() => _protectInputs[_drive] ?? false;
    private bool TrackZero() => _trackZeroInputs[_drive] ?? false;
    private bool IndexAsserted() => _indexInputs[_drive] ?? false;
    private bool IsWriteCommand => _command is Intel8271Constants.WriteSingle or Intel8271Constants.WriteMultiple or Intel8271Constants.WriteDeletedSingle or Intel8271Constants.WriteDeletedMultiple or Intel8271Constants.Format;

    private void SampleReady()
    {
        for (var drive = 0; drive < Intel8271Constants.DriveCount; drive++)
            if (!Ready(drive)) _notReadyLatched[drive] = true;
    }

    private bool CheckDrive()
    {
        SampleReady();
        if (_notReadyLatched[_drive]) { Complete(Intel8271Constants.NotReady); return false; }
        if (_faultInputs[_drive]) { Faulted(); return false; }
        if (IsWriteCommand && WriteProtected()) { Complete(Intel8271Constants.WriteProtected); return false; }
        return true;
    }

    private void Faulted()
    {
        PublishDriveControl((byte)(_driveOutput & ~(Intel8271Constants.OutputWriteEnable | Intel8271Constants.OutputStep | Intel8271Constants.OutputDirection | Intel8271Constants.OutputLowCurrent)));
        Complete(Intel8271Constants.WriteFault);
    }

    private byte DriveInputs()
    {
        SampleReady();
        var value = 0;
        if (Ready(0)) value |= Intel8271Constants.InputReady0;
        if (Ready(1)) value |= Intel8271Constants.InputReady1;
        if (TrackZero()) value |= Intel8271Constants.InputTrackZero;
        if (WriteProtected()) value |= Intel8271Constants.InputWriteProtect;
        if (IndexAsserted()) value |= Intel8271Constants.InputIndex;
        if (_faultInputs[_drive]) value |= Intel8271Constants.InputFault;
        return (byte)value;
    }
}
