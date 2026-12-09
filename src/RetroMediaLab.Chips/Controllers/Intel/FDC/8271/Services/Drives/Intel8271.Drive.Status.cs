using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private bool Ready(int drive) => _readyInputs[drive] ?? false;
    private bool WriteProtected() => _protectInputs[_drive] ?? false;
    private bool TrackZero() => _trackZeroInputs[_drive] ?? false;
    private bool IndexAsserted() => _indexInputs[_drive] ?? false;
    private bool IsWriteCommand => _command is C.WriteSingle or C.WriteMultiple or C.WriteDeletedSingle or C.WriteDeletedMultiple or C.Format;

    private void SampleReady()
    {
        for (var drive = 0; drive < C.DriveCount; drive++)
            if (!Ready(drive)) _notReadyLatched[drive] = true;
    }

    private bool CheckDrive()
    {
        SampleReady();
        if (_notReadyLatched[_drive]) { Complete(C.NotReady); return false; }
        if (_faultInputs[_drive]) { Faulted(); return false; }
        if (IsWriteCommand && WriteProtected()) { Complete(C.WriteProtected); return false; }
        return true;
    }

    private void Faulted()
    {
        PublishDriveControl((byte)(_driveOutput & ~(C.OutputWriteEnable | C.OutputStep | C.OutputDirection | C.OutputLowCurrent)));
        Complete(C.WriteFault);
    }

    private byte DriveInputs()
    {
        SampleReady();
        var value = 0;
        if (Ready(0)) value |= C.InputReady0;
        if (Ready(1)) value |= C.InputReady1;
        if (TrackZero()) value |= C.InputTrackZero;
        if (WriteProtected()) value |= C.InputWriteProtect;
        if (IndexAsserted()) value |= C.InputIndex;
        if (_faultInputs[_drive]) value |= C.InputFault;
        return (byte)value;
    }
}
