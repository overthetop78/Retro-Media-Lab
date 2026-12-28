using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Constants;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C102.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using MasterModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMaster.Constants.MasterModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Services;

/// <summary>Carte interne ADC06 : 65C102 à 4 MHz, 64 Kio de RAM et ROM de démarrage déconnectable.</summary>
internal sealed partial class TurboBoard : ICpuBus, IDisposable
{
    private readonly TubeUla _tube;
    private readonly byte[] _ram = new byte[TurboBoardConstants.RamBytes];
    private readonly byte[] _rom;
    private readonly Cpu65C102 _cpu;
    private readonly Action<bool> _irqChanged;
    private readonly Action<bool> _nmiChanged;
    private readonly Action<bool> _resetChanged;
    private bool _romMapped;
    private bool _resetHeld;
    private long _target;
    // Les entrées auxiliaires de ce bus gardent les niveaux constants d'ICpuBus.
    // IRQ/NMI et le reset Tube restent raccordés par leurs notifications ci-dessous.
    public CpuBusControlSignals ControlSignals => CpuBusControlSignals.None;
    public bool Irq => _irqLevel;
    public bool Nmi => _nmiLevel;
    internal TurboBoard(TubeUla tube, ReadOnlySpan<byte> rom)
    {
        if (rom.Length != TurboBoardConstants.RomBytes) throw new ArgumentException(nameof(rom));
        _tube = tube; _rom = rom.ToArray(); _cpu = new Cpu65C102(this, MasterModelConstants.CpuFrequency * TurboBoardConstants.CyclesPerHostCycle);
        _irqChanged = asserted => RouteSignal(TubeSignalKind.Irq, asserted);
        _nmiChanged = asserted => RouteSignal(TubeSignalKind.Nmi, asserted);
        _resetChanged = asserted => RouteSignal(TubeSignalKind.Reset, asserted);
        _tube.ParasiteIrqChanged = _irqChanged;
        _tube.ParasiteNmiChanged = _nmiChanged;
        _tube.ParasiteResetChanged = _resetChanged;
        _irqLevel = _tube.ParasiteIrq; _cpu.SetIrq(_irqLevel);
        _nmiLevel = _tube.ParasiteNmi; _cpu.SetNmi(_nmiLevel);
        _resetHeld = _tube.ResetHeld;
        _cpu.SetReset(_resetHeld);
        Reset();
    }
    internal void Reset()
    {
        ApplyPendingSignals();
        ResetCore();
    }
    private void ResetCore()
    {
        _romMapped = true;
        if (!_resetHeld) _cpu.Reset();
        _target = _cpu.Cycles;
    }
    internal void RunHostCycle()
    {
        ApplyPendingSignals();
        _target += TurboBoardConstants.CyclesPerHostCycle;
        _cpu.RunClockCyclesUntil(_target);
    }
    internal void RunHostCycles(long hostCycles)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hostCycles);
        ApplyPendingSignals();
        _target = checked(_target + checked(hostCycles * TurboBoardConstants.CyclesPerHostCycle));
        _cpu.RunClockCyclesUntil(_target);
    }
    internal bool UseDynarec
    {
        get => _cpu.UseDynarec;
        set => _cpu.UseDynarec = value;
    }

    public void Dispose()
    {
        try
        {
            if (ReferenceEquals(_tube.ParasiteIrqChanged, _irqChanged))
                _tube.ParasiteIrqChanged = null;
            if (ReferenceEquals(_tube.ParasiteNmiChanged, _nmiChanged))
                _tube.ParasiteNmiChanged = null;
            if (ReferenceEquals(_tube.ParasiteResetChanged, _resetChanged))
                _tube.ParasiteResetChanged = null;
        }
        finally
        {
            try { _cpu.Dispose(); }
            finally { DisableTubeOwnerDispatch(); }
        }
    }

    public void Tick() { }
    public bool TryReadCode(ushort address, out byte value)
    {
        if ((address & ~TubeUla.RegisterAddressMask) == TurboBoardConstants.TubeRegisters)
        {
            value = 0;
            return false;
        }
        value = ReadMemory(address);
        return true;
    }

    public byte Read(ushort address)
    {
        if ((address & ~TubeUla.RegisterAddressMask) == TurboBoardConstants.TubeRegisters) { if ((address & TubeUla.RegisterAddressMask) == 0) _romMapped = false; return ReadTube(address); }
        return ReadMemory(address);
    }

    private byte ReadMemory(ushort address)
        => _romMapped && address >= TurboBoardConstants.RomStart ? _rom[address & (TurboBoardConstants.RomBytes - 1)] : _ram[address];

    public void Write(ushort address, byte value)
    {
        if ((address & ~TubeUla.RegisterAddressMask) == TurboBoardConstants.TubeRegisters) WriteTube(address, value);
        else _ram[address] = value;
    }
}
