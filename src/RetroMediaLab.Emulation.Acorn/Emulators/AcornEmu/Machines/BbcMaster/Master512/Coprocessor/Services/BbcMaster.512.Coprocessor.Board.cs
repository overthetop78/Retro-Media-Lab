using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Contracts;
using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;

/// <summary>Carte 80186 à 10 MHz : RAM 512 Kio, BIOS 16 Kio, Tube en E/S et DMA du processeur.</summary>
internal sealed partial class Master512Board : IDisposable
{
    private const int TubeDmaChannel = 0;
    private const int TubeInterruptPin = 0;
    private const int HoldTimer = 0;
    private const int NmiTimer = 1;
    private readonly Master512Refresh _refresh = new();
    private readonly TubeUla _tube;
    private readonly byte[] _ram = new byte[Master512BoardConstants.RamBytes];
    private readonly byte[] _rom;
    // IC8 : ARDY (50) et SRDY (49) sont tous deux reliés au +5 V sur le schéma 0143,200/C.
    // Les attentes de cette carte proviennent donc des registres chip-select du 80186.
    private readonly Cpu80186 _cpu;
    private readonly Action<bool> _resetChanged;
    private readonly Action<bool> _dmaChanged;
    private readonly Action<bool> _irqChanged;
    private long _target;
    internal Master512Board(TubeUla tube, ReadOnlySpan<byte> rom)
    {
        if (rom.Length != Master512BoardConstants.RomBytes) throw new ArgumentException(nameof(rom));
        _tube = tube; _rom = rom.ToArray(); _cpu = new(ReadBusMemory, WriteBusMemory, ReadPort, WritePort);
        _cpu.TimerOutputChanged = TimerOutputChanged;
        _cpu.HoldAcknowledgeChanged = HoldAcknowledgeChanged;
        _cpu.BusClocksAdvanced = _refresh.AdvanceClocks;
        _cpu.ChipSelectChanged = selected => _refresh.UpperMemorySelected((selected & Cpu80186ChipSelect.Upper) != 0);
        _resetChanged = asserted => RouteSignal(TubeSignalKind.Reset, asserted);
        _dmaChanged = asserted => RouteSignal(TubeSignalKind.Dma, asserted);
        _irqChanged = asserted => RouteSignal(TubeSignalKind.Irq, asserted);
        _tube.ParasiteResetChanged = _resetChanged;
        _tube.DmaRequestChanged = _dmaChanged;
        _tube.ParasiteIrqChanged = _irqChanged;
        _cpu.SetReset(_tube.ResetHeld);
        Reset();
    }
    private void TimerOutputChanged(int timer, bool level)
    {
        if (timer == HoldTimer)
        {
            _refresh.TimerOutput(level);
            _cpu.HoldInput = _refresh.HoldRequested;
        }
        else if (timer == NmiTimer) _cpu.Nmi = !level;
    }
    private void HoldAcknowledgeChanged(bool asserted)
    {
        _refresh.HoldAcknowledged(asserted);
        _cpu.HoldInput = _refresh.HoldRequested;
    }
    internal void Reset()
    {
        ApplyPendingSignals();
        ResetCore();
    }
    private void ResetCore()
    {
        _refresh.Reset();
        _cpu.HoldInput = false;
        _cpu.Reset();
        _cpu.SetTimerInput(HoldTimer, true);
        _cpu.SetTimerInput(NmiTimer, true);
        _cpu.SetDmaRequest(TubeDmaChannel, _tube.DmaRequest);
        _cpu.SetExternalInterrupt(TubeInterruptPin, _tube.ParasiteIrq);
        _target = _cpu.Cycles;
    }
    internal void RunHostCycle()
    {
        ApplyPendingSignals();
        _target += Master512BoardConstants.CyclesPerHostCycle;
        while (_cpu.Cycles < _target)
        {
            _cpu.Step();
        }
    }
    internal void RunHostCycles(long hostCycles)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hostCycles);
        ApplyPendingSignals();
        _target = checked(_target + checked(hostCycles * Master512BoardConstants.CyclesPerHostCycle));
        while (_cpu.Cycles < _target) _cpu.Step();
    }
    internal byte ReadMemory(int address)
    {
        address &= Master512BoardConstants.AddressMask;
        return address >= Master512BoardConstants.RomStart ? _rom[address & (Master512BoardConstants.RomBytes - 1)]
            : _ram[address >= Master512BoardConstants.RamMirrorStart ? address - Master512BoardConstants.RamMirrorOffset : address];
    }
    internal void WriteMemory(int address, byte value)
    {
        address &= Master512BoardConstants.AddressMask;
        if (address < Master512BoardConstants.RomStart) _ram[address >= Master512BoardConstants.RamMirrorStart ? address - Master512BoardConstants.RamMirrorOffset : address] = value;
    }
    private bool TubeSelected => (_cpu.ActiveChipSelect & Cpu80186ChipSelect.Peripheral1) != 0;
    private byte ReadBusMemory(int address)
    {
        if (TubeSelected) return (address & 1) == 0 ? ReadTube((address >> 1) & TubeUla.RegisterAddressMask) : byte.MaxValue;
        if ((_cpu.ActiveChipSelect & Cpu80186ChipSelect.Upper) != 0) return _rom[address & (Master512BoardConstants.RomBytes - 1)];
        return address < Master512BoardConstants.RomStart ? ReadMemory(address) : byte.MaxValue;
    }
    private void WriteBusMemory(int address, byte value)
    {
        if (TubeSelected)
        {
            if ((address & 1) == 0) WriteTube((address >> 1) & TubeUla.RegisterAddressMask, value);
        }
        else if ((_cpu.ActiveChipSelect & Cpu80186ChipSelect.Upper) == 0) WriteMemory(address, value);
    }
    private byte ReadPort(ushort port) => TubeSelected && (port & 1) == 0
        ? ReadTube((port >> 1) & TubeUla.RegisterAddressMask) : byte.MaxValue;
    private void WritePort(ushort port, byte value)
    {
        if (TubeSelected && (port & 1) == 0) WriteTube((port >> 1) & TubeUla.RegisterAddressMask, value);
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
            if (ReferenceEquals(_tube.ParasiteResetChanged, _resetChanged)) _tube.ParasiteResetChanged = null;
            if (ReferenceEquals(_tube.DmaRequestChanged, _dmaChanged)) _tube.DmaRequestChanged = null;
            if (ReferenceEquals(_tube.ParasiteIrqChanged, _irqChanged)) _tube.ParasiteIrqChanged = null;
            if (ReferenceEquals(_tube.ResetParasite?.Target, this)) _tube.ResetParasite = null;
            _cpu.TimerOutputChanged = null;
            _cpu.HoldAcknowledgeChanged = null;
            _cpu.BusClocksAdvanced = null;
            _cpu.ChipSelectChanged = null;
        }
        finally
        {
            try { _cpu.Dispose(); }
            finally { DisableTubeOwnerDispatch(); }
        }
    }

}
