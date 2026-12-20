using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Constants;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C102.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using MasterModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMaster.Constants.MasterModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;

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
    public bool Irq => _tube.ParasiteIrq;
    public bool Nmi => _tube.ParasiteNmi;
    internal TurboBoard(TubeUla tube, ReadOnlySpan<byte> rom)
    {
        if (rom.Length != TurboBoardConstants.RomBytes) throw new ArgumentException(nameof(rom));
        _tube = tube; _rom = rom.ToArray(); _cpu = new Cpu65C102(this, MasterModelConstants.CpuFrequency * TurboBoardConstants.CyclesPerHostCycle);
        _irqChanged = _cpu.SetIrq;
        _nmiChanged = _cpu.SetNmi;
        _resetChanged = asserted =>
        {
            _resetHeld = asserted;
            _cpu.SetReset(asserted);
        };
        _tube.ParasiteIrqChanged = _irqChanged;
        _tube.ParasiteNmiChanged = _nmiChanged;
        _tube.ParasiteResetChanged = _resetChanged;
        _cpu.SetIrq(_tube.ParasiteIrq);
        _cpu.SetNmi(_tube.ParasiteNmi);
        _resetHeld = _tube.ResetHeld;
        _cpu.SetReset(_resetHeld);
        Reset();
    }
    internal void Reset()
    {
        _romMapped = true;
        if (!_resetHeld) _cpu.Reset();
        _target = _cpu.Cycles;
    }
    internal void RunHostCycle()
    {
        _target += TurboBoardConstants.CyclesPerHostCycle;
        while (_cpu.Cycles < _target) _cpu.Clock();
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
        finally { _cpu.Dispose(); }
    }

    public void Tick() { }
    public byte Read(ushort address)
    {
        if ((address & ~TubeUla.RegisterAddressMask) == TurboBoardConstants.TubeRegisters) { if ((address & TubeUla.RegisterAddressMask) == 0) _romMapped = false; return _tube.ParasiteRead(address); }
        return _romMapped && address >= TurboBoardConstants.RomStart ? _rom[address & (TurboBoardConstants.RomBytes - 1)] : _ram[address];
    }
    public void Write(ushort address, byte value)
    {
        if ((address & ~TubeUla.RegisterAddressMask) == TurboBoardConstants.TubeRegisters) _tube.ParasiteWrite(address, value);
        else _ram[address] = value;
    }
}
