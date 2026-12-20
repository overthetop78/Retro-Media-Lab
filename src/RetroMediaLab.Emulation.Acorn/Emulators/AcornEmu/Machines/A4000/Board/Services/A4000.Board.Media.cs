using A4000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants.A4000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Services;

internal partial class A4000Board
{
    private readonly IEmulationDiskImage?[] _disks = new IEmulationDiskImage?[A4000BoardConstants.FloppyDrives];
    private readonly IEmulationDiskImage?[] _hardDisks = new IEmulationDiskImage?[A4000BoardConstants.HardDiskDrives];
    private readonly int[] _floppySpeed = Enumerable.Repeat(A4000BoardConstants.DefaultMechanicalSpeedPercent, A4000BoardConstants.FloppyDrives).ToArray();
    private byte _floppyLatchA;
    private byte _floppyLatchB;

    public void AttachHardDisk(int unit, IEmulationDiskImage? image)
    {
        ValidateHardDisk(unit);
        if(_arm250Board is {} modern)
        {
            if(unit>=modern.HardDiskDriveCount && image is not null)throw new NotSupportedException();
            _hardDisks[unit]=image;modern.Ide?.MediaChanged(unit);return;
        }
        if (_hardDisk is null && image is not null) throw new NotSupportedException();
        _hardDisks[unit] = image;
        _hardDisk?.MediaChanged(unit);
        RefreshHardDiskInterrupt();
    }

    public bool HardDiskActive(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount&&modern.Ide!.Active(unit) : HasHardDiskUnit(unit) && _hardDisk?.Active(unit) == true;
    public bool HardDiskMotor(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount&&_hardDisks[unit] is not null : HasHardDiskUnit(unit) && _hardDisk is not null && _hardDisks[unit] is not null;
    public bool HardDiskWriting(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount&&modern.Ide!.Active(unit)&&modern.Ide.Writing : HardDiskActive(unit) && _hardDisk!.Unit == unit && _hardDisk.Writing;
    public long HardDiskSeekCount(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount?modern.Ide!.SeekCount(unit):0 : HasHardDiskUnit(unit) ? _hardDisk?.SeekCount(unit) ?? 0 : 0;
    public long HardDiskReadBlocks(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount?modern.Ide!.ReadBlocks(unit):0 : HasHardDiskUnit(unit) ? _hardDisk?.ReadBlocks(unit) ?? 0 : 0;
    public long HardDiskWrittenBlocks(int unit) => _arm250Board is {} modern ? unit>=0&&unit<modern.HardDiskDriveCount?modern.Ide!.WrittenBlocks(unit):0 : HasHardDiskUnit(unit) ? _hardDisk?.WrittenBlocks(unit) ?? 0 : 0;

    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null)
    {
        ValidateHardDisk(unit);
        if(_arm250Board is {} modern){modern.Ide?.Configure(unit,latencyMilliseconds,writeLatencyMilliseconds??latencyMilliseconds,speedPercent);return;}
        _hardDisk?.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    }

    private static bool HasHardDiskUnit(int unit) => unit >= 0 && unit < A4000BoardConstants.HardDiskDrives;

    private static void ValidateHardDisk(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, A4000BoardConstants.HardDiskDrives);
    }

    public void AttachFloppy(int index, IEmulationDiskImage? image)
    {
        ValidateDrive(index);

        if (_arm250Board is { } modern)
        {
            modern.Floppy.BeforeMediaChange(index);
            _disks[index] = image;
            modern.Floppy.MediaChanged(index);
            RefreshControlInputs();
            return;
        }

        if (_floppy.Active && _floppy.Drive == index)
        {
            _floppy.Reset();
        }

        _disks[index] = image;
        _floppy.MediaChanged(index);
        RefreshControlInputs();
    }

    public bool FloppyActive(int index) => _arm250Board is {} modern ? modern.Floppy.Active(index) : _floppy.Selected && _floppy.Drive == index && _floppy.Active;
    public bool FloppyMotor(int index) => _arm250Board is {} modern ? modern.Floppy.Motor(index) : _floppy.Selected && _floppy.Drive == index && (_floppyLatchA & A4000BoardConstants.FloppyMotor) == 0;
    public bool FloppyReading(int index) => _arm250Board is {} modern ? modern.Floppy.Reading(index) : FloppyActive(index) && _floppy.Reading;
    public bool FloppyWriting(int index) => _arm250Board is {} modern ? modern.Floppy.Writing(index) : FloppyActive(index) && _floppy.Writing;
    public long FloppySeekSteps(int index) => _arm250Board is {} modern ? modern.Floppy.SeekSteps(index) : _floppy.SeekSteps(index);
    public long FloppyReadBytes(int index) => _arm250Board is {} modern ? modern.Floppy.ReadBytes(index) : _floppy.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _arm250Board is {} modern ? modern.Floppy.WrittenBytes(index) : _floppy.WrittenBytes(index);

    public void ConfigureFloppySpeed(int index, int percent)
    {
        ValidateDrive(index);
        ArgumentOutOfRangeException.ThrowIfNegative(percent);
        _floppySpeed[index] = percent;
        if(_arm250Board is {} modern)
        {
            modern.Floppy.MechanicalSpeedPercent = percent;
            return;
        }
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
        _floppy.MotorOverride = (value & A4000BoardConstants.FloppyMotor) == 0;
        _floppy.Selected = false;
        for (var drive = 0; drive < A4000BoardConstants.FloppyDrives; drive++)
        {
            if ((value & (1 << drive)) != 0) continue;
            _floppy.Selected = true;
            _floppy.Drive = drive;
        }
        _floppy.Side = (value & A4000BoardConstants.FloppySide) == 0 ? 1 : 0;
        _floppy.MechanicalSpeedPercent = _floppySpeed[_floppy.Drive];
        RefreshControlInputs();
    }

    private void WriteFloppyLatchB(byte value)
    {
        _floppyLatchB = value;
        _floppy.DoubleDensity = (value & A4000BoardConstants.FloppyDensity) == 0;
        _floppy.SetReset((value & A4000BoardConstants.FloppyReset) == 0);
        RefreshControlInputs();
    }
}
