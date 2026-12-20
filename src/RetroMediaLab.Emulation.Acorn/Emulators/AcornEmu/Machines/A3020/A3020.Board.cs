using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Constants.Arm250BoardConstants;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Services;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
using RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Contracts;
using RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using A3020BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants.A3020BoardConstants;
using Arm250Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Services;

/// <summary>Carte propre à la machine A3020 ; assemblage de ses composants et gestion de son fonctionnement.</summary>
internal partial class A3020Board : IArmBus, IAcornMachine, IDisposable
{
    private readonly IArm250Memory _memc;
    private readonly IArm250Io _ioc;
    private readonly IArm250Video _vidc;
    private readonly ArchimedesKeyboard _keyboard = new();
    private readonly Pcf8583 _cmos;
    private readonly ICpuArm26 _cpu;
    private readonly Wd1770Drive _floppy = null!;
    private readonly Arm250? _integrated;
    private readonly Arm250Board? _arm250Board;
    private readonly Mos6551? _serial;
    private readonly int _floppyDriveCount;
    private readonly Hd63463? _hardDisk;
    private readonly int _cpuClockHz;
    private readonly bool _stretchInternalCycles;
    private int _lastBusMasterTicks;
    private bool _mergeInternalCyclePending;
    private readonly int _memoryMasterTicks;
    private readonly int _iocMasterTicks = A3020BoardConstants.MasterClockHz / A3020BoardConstants.IocClockHz;
    private readonly int _floppyMasterTicks = A3020BoardConstants.MasterClockHz / A3020BoardConstants.ReferenceClockHz;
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

    protected A3020Board(ReadOnlyMemory<byte> rom, int ramBytes,
        int cpuClockHz = Arm250BoardConstants.CpuClockHz,
        int memoryClockHz = Arm250BoardConstants.CpuClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = A3020BoardConstants.FloppyDrives, bool serialPort = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cpuClockHz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(memoryClockHz);
        if (!Enum.IsDefined(memoryRevision)) throw new ArgumentOutOfRangeException(nameof(memoryRevision));
        if (A3020BoardConstants.MasterClockHz % memoryClockHz != 0) throw new ArgumentOutOfRangeException(nameof(memoryClockHz));
        ArgumentOutOfRangeException.ThrowIfLessThan(floppyDrives, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(floppyDrives, A3020BoardConstants.FloppyDrives);
        _floppyDriveCount = floppyDrives;
        _cpuClockHz = cpuClockHz;
        _memoryMasterTicks = A3020BoardConstants.MasterClockHz / memoryClockHz;
        _stretchInternalCycles = false;
        _integrated = new Arm250(this, rom, ramBytes);
        _memc = _integrated;
        _ioc = _integrated;
        _vidc = _integrated;
        _cmos = new Pcf8583(A3020BoardConstants.IocClockHz, initialTime, initialRam: initialCmosRam);
        _ioc.KeyboardTransmitted = _keyboard.Write;
        _ioc.ControlWritten = WriteControlPins;
        if (serialPort)
        {
            _serial = new Mos6551(A3020BoardConstants.IocClockHz, variant: Mos6551Variant.Rockwell65C51);
            _ioc.BaudTransitions = _serial.AdvanceReceiveClock;
            _serial.InterruptChanged = active => _ioc.SetIrqB(A3020BoardConstants.SerialInterrupt, active);
        }
        if (st506)
        {
            _hardDisk = new Hd63463(unit => _hardDisks[unit], A3020BoardConstants.IocClockHz, driveSignals: unit => _hardDisks[unit]?.Mechanics);
            _hardDisk.InterruptChanged = _ => RefreshHardDiskInterrupt();
            _hardDisk.DataRequestChanged = _ => RefreshHardDiskInterrupt();
        }
        _arm250Board=new Arm250Board(_integrated!,index=>_disks[index],index=>_hardDisks[index]);
        _cpu = _integrated;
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
        if (_integrated is not null) _integrated.Dispose();
        else _cpu.Dispose();
    }

    public byte[] RunFrame()
    {
        var frame = _vidc.Frame;
        var start = _masterTicks;
        var limit = start + Math.Max(A3020BoardConstants.MasterClockHz / A3020BoardConstants.InitialFrameRate, _vidc.FrameMasterClocks ?? 0);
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
        _lastFrameSeconds = (double)(_masterTicks - start) / A3020BoardConstants.MasterClockHz;
        return _vidc.CompletedFrame;
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot);
        _arm250Board?.SetInput(snapshot.Controllers);
        if (_keyboard.Break && !_break) Reset(false);
        _break = _keyboard.Break;
    }

    public byte[] ReadNonvolatileMemory() => _cmos.ReadNonvolatileMemory();
    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes) => _cmos.WriteNonvolatileMemory(bytes);

    public void Reset(bool cold)
    {
        if(_integrated is null){_ioc.Reset(cold);_memc.Reset(cold);}else _integrated.ResetPeripherals(cold);
        _floppy?.Reset();
        _arm250Board?.Reset(cold);
        _serial?.Reset();
        _hardDisk?.Reset();
        _cmos.ResetBus();
        if (cold)
        {
            if(_integrated is null)_vidc.Reset();
            _keyboard.Reset();
            _audio.Clear();
            _audioPhase = 0;
            _speakerLeft = _speakerRight = 0;
            _masterTicks = _cpuPhase = 0;
            _lastFrameSeconds = 0;
        }
        _dmaTicks = 0;
        _refreshTicks = A3020BoardConstants.RefreshPeriodMemoryCycles * _memoryMasterTicks;
        _busLocked = _cpuBusBusy = false;
        _lastBusMasterTicks = _memoryMasterTicks;
        _mergeInternalCyclePending = false;
        if(_arm250Board is null){WriteFloppyLatchA(A3020BoardConstants.InitialFloppyLatchA);WriteFloppyLatchB(0);}
        RefreshControlInputs();
        _cpu.Reset();
    }

    private void WriteControlPins(byte pins)
    {
        _cmos.WriteLines((pins & A3020BoardConstants.CmosClockPin) != 0, (pins & A3020BoardConstants.CmosDataPin) != 0);
        RefreshControlInputs();
    }

    private void RefreshHardDiskInterrupt() =>
        _ioc.SetIrqB(A3020BoardConstants.HardDiskInterrupt, _hardDisk is { } controller && (controller.Irq || controller.Drq));

    private void RefreshControlInputs()
    {
        var pins = Arm250Chip.HardwareDescription.ControlInputMask;
        if (!_cmos.Sda) pins &= unchecked((byte)~A3020BoardConstants.CmosDataPin);
        if(_arm250Board is {} modern)
        {
            if(modern.SuperIo.SerialInterrupt)pins&=0xef;
            _ioc.SetControlInputs(pins);
            return;
        }
        if (!_floppy.Selected || _disks[_floppy.Drive] is null) pins &= unchecked((byte)~A3020BoardConstants.FloppyReadyPin);
        _ioc.SetControlInputs(pins);
        _ioc.SetFiq(A3020BoardConstants.FloppyDrqFiq, _floppy.Drq);
        _ioc.SetFiq(A3020BoardConstants.FloppyIrqFiq, _floppy.Irq);
    }
}
