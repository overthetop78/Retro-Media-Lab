using ArchimedesBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;

internal partial class ArchimedesArm3Board
{
    private readonly IEmulationDiskImage?[] _disks = new IEmulationDiskImage?[ArchimedesBoardConstants.FloppyDrives];
    private readonly IEmulationDiskImage?[] _hardDisks = new IEmulationDiskImage?[ArchimedesBoardConstants.HardDiskDrives];
    private readonly int[] _floppySpeed = Enumerable.Repeat(ArchimedesBoardConstants.DefaultMechanicalSpeedPercent, ArchimedesBoardConstants.FloppyDrives).ToArray();
    private byte _floppyLatchA;
    private byte _floppyLatchB;

    public void AttachHardDisk(int unit, IEmulationDiskImage? image)
    {
        ValidateHardDisk(unit);
        if (_hardDisk is null && image is not null) throw new NotSupportedException();
        _hardDisks[unit] = image;
        _hardDisk?.MediaChanged(unit);
        RefreshHardDiskInterrupt();
    }

    public bool HardDiskActive(int unit) => HasHardDiskUnit(unit) && _hardDisk?.Active(unit) == true;
    public bool HardDiskMotor(int unit) => HasHardDiskUnit(unit) && _hardDisk is not null && _hardDisks[unit] is not null;
    public bool HardDiskWriting(int unit) => HardDiskActive(unit) && _hardDisk!.Unit == unit && _hardDisk.Writing;
    public long HardDiskSeekCount(int unit) => HasHardDiskUnit(unit) ? _hardDisk?.SeekCount(unit) ?? 0 : 0;
    public long HardDiskReadBlocks(int unit) => HasHardDiskUnit(unit) ? _hardDisk?.ReadBlocks(unit) ?? 0 : 0;
    public long HardDiskWrittenBlocks(int unit) => HasHardDiskUnit(unit) ? _hardDisk?.WrittenBlocks(unit) ?? 0 : 0;

    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null)
    {
        ValidateHardDisk(unit);
        _hardDisk?.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    }

    private static bool HasHardDiskUnit(int unit) => unit >= 0 && unit < ArchimedesBoardConstants.HardDiskDrives;

    private static void ValidateHardDisk(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, ArchimedesBoardConstants.HardDiskDrives);
    }

    public void AttachFloppy(int index, IEmulationDiskImage? image)
    {
        ValidateDrive(index);


        if (_floppy.Active && _floppy.Drive == index)
        {
            _floppy.Reset();
        }

        _disks[index] = image;
        _floppy.MediaChanged(index);
        RefreshControlInputs();
    }

    public bool FloppyActive(int index) => _floppy.Selected && _floppy.Drive == index && _floppy.Active;
    public bool FloppyMotor(int index) => _floppy.Selected && _floppy.Drive == index && (_floppyLatchA & ArchimedesBoardConstants.FloppyMotor) == 0;
    public bool FloppyReading(int index) => FloppyActive(index) && _floppy.Reading;
    public bool FloppyWriting(int index) => FloppyActive(index) && _floppy.Writing;
    public long FloppySeekSteps(int index) => _floppy.SeekSteps(index);
    public long FloppyReadBytes(int index) => _floppy.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _floppy.WrittenBytes(index);

    public void ConfigureFloppySpeed(int index, int percent)
    {
        ValidateDrive(index);
        ArgumentOutOfRangeException.ThrowIfNegative(percent);
        _floppySpeed[index] = percent;
        if (_floppy.Drive == index) _floppy.MechanicalSpeedPercent = percent;
    }

    private void ValidateDrive(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _floppyDriveCount);
    }

    private void WriteFloppyLatchA(byte value)
    {
        _floppyLatchA = value;
        _floppy.MotorOverride = (value & ArchimedesBoardConstants.FloppyMotor) == 0;
        _floppy.Selected = false;
        for (var drive = 0; drive < ArchimedesBoardConstants.FloppyDrives; drive++)
        {
            if ((value & (1 << drive)) != 0) continue;
            _floppy.Selected = true;
            _floppy.Drive = drive;
        }
        _floppy.Side = (value & ArchimedesBoardConstants.FloppySide) == 0 ? 1 : 0;
        _floppy.MechanicalSpeedPercent = _floppySpeed[_floppy.Drive];
        RefreshControlInputs();
    }

    private void WriteFloppyLatchB(byte value)
    {
        _floppyLatchB = value;
        _floppy.DoubleDensity = (value & ArchimedesBoardConstants.FloppyDensity) == 0;
        _floppy.SetReset((value & ArchimedesBoardConstants.FloppyReset) == 0);
        RefreshControlInputs();
    }
}
