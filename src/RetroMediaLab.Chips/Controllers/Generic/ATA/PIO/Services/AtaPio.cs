using RetroMediaLab.Chips.Controllers.Generic.ATA.PIO.Enums;
using C = RetroMediaLab.Chips.Controllers.Generic.ATA.PIO.Constants.AtaConstants;
using S = RetroMediaLab.Chips.Controllers.Generic.ATA.PIO.Constants.AtaTimingConstants;

namespace RetroMediaLab.Chips.Controllers.Generic.ATA.PIO.Services;

/// <summary>ATA command block and PIO channel. The board supplies its clock and borrowed images.</summary>
/// <remarks>Seagate 36111-001 rev. C, sections 4–5. No file, thread, or image is owned here.</remarks>
public sealed partial class AtaPio
{
    private sealed class Drive
    {
        public readonly byte[] Buffer = new byte[C.SectorBytes * C.MaximumMultiple];
        public IDiskSectors? Image;
        public IDriveSignals? Signals;
        public byte Error = C.DiagnosticPassed;
        public byte Features;
        public byte Count = 1;
        public byte Sector = 1;
        public byte CylinderLow;
        public byte CylinderHigh;
        public byte Head;
        public byte Status = C.IdleStatus;
        public int Heads;
        public int Sectors;
        public int Multiple;
        public int Track;
        public bool EightBit;
        public bool PreserveSettings;
        public bool Interrupt;
        public int ReadLatency = S.DefaultHardDiskLatencyMilliseconds;
        public int WriteLatency = S.DefaultHardDiskLatencyMilliseconds;
        public int Speed = S.DefaultSpeedPercent;
        public long Reads;
        public long Writes;
        public long Seeks;
    }

    private readonly Func<int, IDiskSectors?> _disk;
    private readonly Func<int, IDriveSignals?>? _driveSignals;
    private readonly int _clock;
    private readonly Drive[] _drives = [new(), new()];
    private AtaPhase _phase;
    private AtaCommand _command;
    private byte _control;
    private int _unit;
    private int _remaining;
    private int _offset;
    private int _length;
    private int _committed;
    private long _delay;
    private byte _transferError;
    private bool _dataOnly;
    private bool _firstWrite;
    private bool _irq;
    private bool _addressWrapped;
    private Drive Current => _drives[_unit];

    public AtaPio(Func<int, IDiskSectors?> disk, int ticksPerSecond = C.DefaultClockHz, Func<int, IDriveSignals?>? driveSignals = null)
    {
        ArgumentNullException.ThrowIfNull(disk);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        _disk = disk;
        _driveSignals = driveSignals;
        _clock = ticksPerSecond;
        Reset();
    }

    public Action<bool>? InterruptChanged { get; set; }
    public bool Irq => _irq;
    public bool Busy => (Current.Status & C.Busy) != 0;
    public bool Drq => (Current.Status & C.DataRequest) != 0;
    public int Unit => _unit;
    public long ReadBlocks(int unit) => _drives[CheckedUnit(unit)].Reads;
    public long WrittenBlocks(int unit) => _drives[CheckedUnit(unit)].Writes;
    public long SeekCount(int unit) => _drives[CheckedUnit(unit)].Seeks;
    public bool Active(int unit) => CheckedUnit(unit) == _unit && _phase is not (AtaPhase.Idle or AtaPhase.Reset);
    public bool Writing => Active(_unit) && _command is AtaCommand.WriteSectors or AtaCommand.WriteSectorsNoRetry or AtaCommand.WriteMultiple;

    public void Configure(int unit, int readLatency, int writeLatency, int speedPercent)
    {
        var drive = _drives[CheckedUnit(unit)];
        ArgumentOutOfRangeException.ThrowIfNegative(readLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(readLatency, S.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(writeLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(writeLatency, S.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(speedPercent);
        drive.ReadLatency = readLatency;
        drive.WriteLatency = writeLatency;
        drive.Speed = speedPercent;
    }

    public void Reset()
    {
        _control = 0;
        _unit = 0;
        BeginReset(hardware: true);
    }

    public ushort ReadCommand(int register)
    {
        ObserveImageChange();
        if (_disk(_unit) is null) return C.OpenBusWord;
        switch ((AtaRegister)(register & C.RegisterMask))
        {
            case AtaRegister.Data: return ReadData();
            case AtaRegister.ErrorFeatures: return Current.Error;
            case AtaRegister.SectorCount: return Current.Count;
            case AtaRegister.SectorNumber: return Current.Sector;
            case AtaRegister.CylinderLow: return Current.CylinderLow;
            case AtaRegister.CylinderHigh: return Current.CylinderHigh;
            case AtaRegister.DriveHead: return Current.Head;
            default:
                var status = Current.Status;
                Current.Interrupt = false;
                UpdateInterrupt();
                return status;
        }
    }

    public void WriteCommand(int register, ushort value)
    {
        ObserveImageChange();
        var selectedRegister = (AtaRegister)(register & C.RegisterMask);
        if (selectedRegister == AtaRegister.Data) { WriteData(value); return; }
        if (_phase != AtaPhase.Idle) return;
        if (selectedRegister == AtaRegister.DriveHead)
        {
            _unit = (value & C.DriveSelect) == 0 ? 0 : 1;
            ObserveImageChange();
            Current.Head = (byte)value;
            UpdateInterrupt();
            return;
        }
        switch (selectedRegister)
        {
            case AtaRegister.ErrorFeatures: Current.Features = (byte)value; break;
            case AtaRegister.SectorCount: Current.Count = (byte)value; break;
            case AtaRegister.SectorNumber: Current.Sector = (byte)value; break;
            case AtaRegister.CylinderLow: Current.CylinderLow = (byte)value; break;
            case AtaRegister.CylinderHigh: Current.CylinderHigh = (byte)value; break;
            case AtaRegister.StatusCommand: StartCommand((byte)value); break;
        }
    }

    public byte ReadControl(int register)
    {
        ObserveImageChange();
        if (_disk(_unit) is null) return C.OpenBusByte;
        return register switch
        {
            C.ControlRegister => Current.Status,
            C.AddressRegister => (byte)((_unit == 0 ? C.MasterSelected : C.SlaveSelected)
                | (~(Current.Head << C.HeadAddressShift) & C.HeadAddressMask)
                | (Writing ? C.AddressWriteGate : 0)),
            _ => C.OpenBusByte
        };
    }

    public void WriteControl(int register, byte value)
    {
        if (register != C.ControlRegister) return;
        var wasReset = (_control & C.SoftwareReset) != 0;
        _control = value;
        if ((value & C.SoftwareReset) != 0)
        {
            _phase = AtaPhase.Reset;
            _delay = 0;
            foreach (var drive in _drives)
            {
                drive.Status = C.Busy;
                drive.Interrupt = false;
                drive.Signals?.SetActivity(false, false);
            }
        }
        else if (wasReset) BeginReset(hardware: false);
        UpdateInterrupt();
    }

    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        ObserveImageChange();
        while (ticks > 0 && _delay > 0)
        {
            var elapsed = Math.Min(ticks, _delay);
            ticks -= (int)elapsed;
            _delay -= elapsed;
            if (_delay == 0) ExecuteEvent();
        }
    }

    private void BeginReset(bool hardware)
    {
        _phase = AtaPhase.Reset;
        _unit = 0;
        _remaining = _offset = _length = 0;
        for (var unit = 0; unit < _drives.Length; unit++)
        {
            var drive = _drives[unit];
            drive.Image = _disk(unit);
            drive.Signals = drive.Image is null ? null : _driveSignals?.Invoke(unit);
            drive.Signals?.SetActivity(false, false);
            ResetRegisters(drive);
            DefaultGeometry(drive);
            if (hardware || !drive.PreserveSettings)
            {
                drive.Multiple = 0;
                drive.EightBit = drive.PreserveSettings = false;
            }
            drive.Status = C.Busy;
        }
        ScheduleDelay(Current.ReadLatency);
        UpdateInterrupt();
    }

    private void ObserveImageChange()
    {
        var image = _disk(_unit);
        if (ReferenceEquals(Current.Image, image)) return;
        var interrupted = _phase is not (AtaPhase.Idle or AtaPhase.Reset);
        var head = Current.Head;
        Current.Image = image;
        Current.Signals = image is null ? null : _driveSignals?.Invoke(_unit);
        ResetRegisters(Current);
        Current.Head = head;
        DefaultGeometry(Current);
        Current.Multiple = 0;
        Current.EightBit = Current.PreserveSettings = false;
        if (interrupted) Finish(C.AbortError);
        else
        {
            Current.Status = _phase == AtaPhase.Reset ? C.Busy : C.IdleStatus;
            UpdateInterrupt();
        }
    }

    private static void ResetRegisters(Drive drive)
    {
        drive.Error = C.DiagnosticPassed;
        drive.Count = drive.Sector = 1;
        drive.CylinderLow = drive.CylinderHigh = drive.Head = drive.Features = 0;
        drive.Interrupt = false;
    }

    private static void DefaultGeometry(Drive drive)
    {
        var image = drive.Image;
        drive.Heads = image is { Heads: > 0 and <= C.MaximumHeads } ? image.Heads : 0;
        var trackBytes = image is null ? 0 : (long)image.SectorsPerTrack * image.SectorSize;
        drive.Sectors = trackBytes > 0 && trackBytes % C.SectorBytes == 0
            && trackBytes / C.SectorBytes <= C.MaximumSectorsPerTrack ? (int)(trackBytes / C.SectorBytes) : 0;
    }

    private void Schedule(AtaPhase phase, bool writing = false)
    {
        _phase = phase;
        Current.Status = C.Busy;
        ScheduleDelay(writing ? Current.WriteLatency : Current.ReadLatency);
    }

    private void ScheduleDelay(int milliseconds) => _delay = Current.Speed == 0 ? 1
        : Math.Max(1, (long)_clock * milliseconds * S.DefaultSpeedPercent
            / C.MillisecondsPerSecond / Current.Speed);

    private void Finish(byte error = 0, bool interrupt = true, bool writeFault = false)
    {
        _phase = AtaPhase.Idle;
        _delay = 0;
        Current.Error = error;
        Current.Status = (byte)(C.IdleStatus | (error != 0 ? C.Error : 0) | (writeFault ? C.WriteFault : 0));
        Current.Signals?.SetActivity(false, false);
        if (interrupt) Current.Interrupt = true;
        UpdateInterrupt();
    }

    private void UpdateInterrupt()
    {
        var irq = (_control & (C.DisableInterrupt | C.SoftwareReset)) == 0
            && _disk(_unit) is not null && Current.Interrupt;
        if (irq == _irq) return;
        _irq = irq;
        InterruptChanged?.Invoke(irq);
    }

    private static int CheckedUnit(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, C.DriveCount);
        return unit;
    }
}
