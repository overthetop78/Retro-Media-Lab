using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.Memory.VLSI.VL86C110.Services;
using RetroMediaLab.Chips.IO.VLSI.VL86C410.Services;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
using RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Contracts;
using RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using ArchimedesBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;

/// <summary>Carte propre à la machine Archimedes ; assemblage de ses composants et gestion de son fonctionnement.</summary>
internal partial class ArchimedesArm3Board : IArmBus, IAcornMachine, IDisposable
{
    private readonly Vl86C110 _memc;
    private readonly Vl86C410 _ioc;
    private readonly Vl86C310 _vidc;
    private readonly ArchimedesKeyboard _keyboard = new();
    private readonly Pcf8583 _cmos;
    private readonly ICpuArm26 _cpu;
    private readonly Wd1770Drive _floppy = null!;
    private readonly Mos6551? _serial;
    private readonly int _floppyDriveCount;
    private readonly Hd63463? _hardDisk;
    private readonly int _cpuClockHz;
    private readonly byte[] _firmwareHash;
    private readonly bool _stretchInternalCycles;
    private int _lastBusMasterTicks;
    private bool _mergeInternalCyclePending;
    private readonly int _memoryMasterTicks;
    private readonly int _iocMasterTicks = ArchimedesBoardConstants.MasterClockHz / ArchimedesBoardConstants.IocClockHz;
    private readonly int _floppyMasterTicks = ArchimedesBoardConstants.MasterClockHz / ArchimedesBoardConstants.ReferenceClockHz;
    private long _masterTicks;
    private long _cpuPhase;
    private int _dmaTicks;
    private int _refreshTicks;
    private bool _busLocked;
    private bool _cpuBusBusy;
    private bool _break;
    private double _lastFrameSeconds;
    private long _cpuFrame;
    private long _cpuFrameLimit;
    private Func<bool>? _continueCpuFrame;

    private bool ContinueCpuFrame() => _vidc.Frame == _cpuFrame && _masterTicks < _cpuFrameLimit;

    protected ArchimedesArm3Board(ReadOnlyMemory<byte> rom, int ramBytes,
        int cpuClockHz = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Constants.ArchimedesModelConstants.Arm3ClockHz,
        int memoryClockHz = ArchimedesBoardConstants.ReferenceClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = ArchimedesBoardConstants.FloppyDrives, bool serialPort = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cpuClockHz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(memoryClockHz);
        if (!Enum.IsDefined(memoryRevision)) throw new ArgumentOutOfRangeException(nameof(memoryRevision));
        if (ArchimedesBoardConstants.MasterClockHz % memoryClockHz != 0) throw new ArgumentOutOfRangeException(nameof(memoryClockHz));
        ArgumentOutOfRangeException.ThrowIfLessThan(floppyDrives, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(floppyDrives, ArchimedesBoardConstants.FloppyDrives);
        _floppyDriveCount = floppyDrives;
        _firmwareHash = System.Security.Cryptography.SHA256.HashData(rom.Span);
        _cpuClockHz = cpuClockHz;
        _memoryMasterTicks = ArchimedesBoardConstants.MasterClockHz / memoryClockHz;
        _stretchInternalCycles = false;
        _memc = new Vl86C110(ramBytes, rom);
        _ioc = new Vl86C410();
        _vidc = new Vl86C310();
        _memc.SoundInterruptChanged = active => _ioc.SetIrqB(ArchimedesBoardConstants.SoundInterrupt, active);
        _vidc.FlybackChanged = _ioc.SetFlyback;
        _vidc.VideoFrameStarted = _memc.BeginVideoFrame;
        _vidc.CursorFrameStarted = _memc.BeginCursorFrame;
        _cmos = new Pcf8583(ArchimedesBoardConstants.IocClockHz, initialTime, initialRam: initialCmosRam);
        _floppy = new Wd1770Drive(index => _disks[index], ArchimedesBoardConstants.ReferenceClockHz, Wd177xModel.Wd1772, ArchimedesBoardConstants.FloppyDrives);
        _ioc.KeyboardTransmitted = _keyboard.Write;
        _ioc.ControlWritten = WriteControlPins;
        if (serialPort)
        {
            _serial = new Mos6551(ArchimedesBoardConstants.IocClockHz, variant: Mos6551Variant.Rockwell65C51);
            _ioc.BaudTransitions = _serial.AdvanceReceiveClock;
            _serial.InterruptChanged = active => _ioc.SetIrqB(ArchimedesBoardConstants.SerialInterrupt, active);
        }
        if (st506)
        {
            _hardDisk = new Hd63463(unit => _hardDisks[unit], ArchimedesBoardConstants.IocClockHz, driveSignals: unit => _hardDisks[unit]?.Mechanics);
            _hardDisk.InterruptChanged = _ => RefreshHardDiskInterrupt();
            _hardDisk.DataRequestChanged = _ => RefreshHardDiskInterrupt();
        }
        _cpu = new CpuArm26(this, Arm26Configuration.Arm3);
        Reset(true);
    }

    public bool Irq => _ioc.Irq;
    public bool Fiq => _ioc.Fiq;
    internal int Width => _vidc.Width;
    internal int Height => _vidc.Height;
    internal long MasterTicks => _masterTicks;
    internal long Instructions => _cpu.Instructions;
    internal uint ProgramCounter => _cpu.PC;
    internal void Step() => _cpu.Step();
    internal bool UseDynarec { get => _cpu.UseDynarec; set => _cpu.UseDynarec = value; }
    internal long NativeInstructions => _cpu.NativeInstructions;

    public void Dispose()
    {
        _cpu.Dispose();
    }

    public byte[] RunFrame()
    {
        var frame = _vidc.Frame;
        var start = _masterTicks;
        var limit = start + Math.Max(ArchimedesBoardConstants.MasterClockHz / ArchimedesBoardConstants.InitialFrameRate, _vidc.FrameMasterClocks ?? 0);
        if (_cpu.UseDynarec)
        {
            _cpuFrame = frame;
            _cpuFrameLimit = limit;
            _cpu.RunWhile(_continueCpuFrame ??= ContinueCpuFrame);
        }
        else
        {
            while (_vidc.Frame == frame && _masterTicks < limit) _cpu.Step();
        }
        _lastFrameSeconds = (double)(_masterTicks - start) / ArchimedesBoardConstants.MasterClockHz;
        return _vidc.CompletedFrame;
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot);
        if (_keyboard.Break && !_break) Reset(false);
        _break = _keyboard.Break;
    }

    public byte[] ReadNonvolatileMemory() => _cmos.ReadNonvolatileMemory();
    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes) => _cmos.WriteNonvolatileMemory(bytes);

    public void Reset(bool cold)
    {
        _ioc.Reset(cold);_memc.Reset(cold);
        _floppy?.Reset();
        _serial?.Reset();
        _hardDisk?.Reset();
        _cmos.ResetBus();
        if (cold)
        {
            _vidc.Reset();
            _keyboard.Reset();
            _audio.Clear();
            _audioPhase = 0;
            _speakerLeft = _speakerRight = 0;
            _masterTicks = _cpuPhase = 0;
            _lastFrameSeconds = 0;
        }
        _dmaTicks = 0;
        _refreshTicks = ArchimedesBoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
        _busLocked = _cpuBusBusy = false;
        _lastBusMasterTicks = _memoryMasterTicks;
        _mergeInternalCyclePending = false;
        WriteFloppyLatchA(ArchimedesBoardConstants.InitialFloppyLatchA);WriteFloppyLatchB(0);
        RefreshControlInputs();
        _cpu.Reset();
    }

    private void WriteControlPins(byte pins)
    {
        _cmos.WriteLines((pins & ArchimedesBoardConstants.CmosClockPin) != 0, (pins & ArchimedesBoardConstants.CmosDataPin) != 0);
        RefreshControlInputs();
    }

    private void RefreshHardDiskInterrupt() =>
        _ioc.SetIrqB(ArchimedesBoardConstants.HardDiskInterrupt, _hardDisk is { } controller && (controller.Irq || controller.Drq));

    private void RefreshControlInputs()
    {
        var pins = Vl86C410.PinDescription.ControlInputMask;
        if (!_cmos.Sda) pins &= unchecked((byte)~ArchimedesBoardConstants.CmosDataPin);
        if (!_floppy.Selected || _disks[_floppy.Drive] is null) pins &= unchecked((byte)~ArchimedesBoardConstants.FloppyReadyPin);
        _ioc.SetControlInputs(pins);
        _ioc.SetFiq(ArchimedesBoardConstants.FloppyDrqFiq, _floppy.Drq);
        _ioc.SetFiq(ArchimedesBoardConstants.FloppyIrqFiq, _floppy.Irq);
    }
}
