using RetroMediaLab.Chips.CPU.Common.Interfaces;
using System.Globalization;
using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

/// <summary>MC6809 : registres, bus 16 bits big-endian et horloge E.</summary>
/// <remarks>La carte fournit le bus et la référence temporelle ; les phases E/Q,
/// entrées retenues et séquences du processeur restent dans la puce.</remarks>
public sealed partial class Cpu6809
{
    private readonly ICpuBus _bus;
    private bool _resetSequence;

    public Cpu6809(ICpuBus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
        _clockBus = bus as Interfaces.ICpu6809ClockBus;
        _cyclePins = bus as ICpuBusCyclePins;
    }

    public byte A { get; private set; }
    public byte B { get; private set; }
    public byte DP { get; private set; }
    public byte CC { get; private set; }
    public ushort X { get; private set; }
    public ushort Y { get; private set; }
    public ushort U { get; private set; }
    public ushort S { get; private set; }
    public ushort PC { get; private set; }
    public long Cycles { get; private set; }
    private bool _irqInput;
    private bool _firqInput;
    private bool _nmiInput;
    private bool _irqClocked;
    private bool _firqClocked;
    private bool _irqSampled;
    private bool _firqSampled;
    private bool _nmiClocked;
    private int _interruptClockStages;
    private bool _interruptsInhibited;
    /// <summary>Retained logical-active IRQ level; sampled by the processor's interrupt phase.</summary>
    public void SetIrq(bool active)
    {
        if (_irqInput == active) return;
        _irqInput = active;
        _interruptClockStages = Cpu6809Constants.InterruptClockStages;
    }
    public void SetFirq(bool active)
    {
        if (_firqInput == active) return;
        _firqInput = active;
        _interruptClockStages = Cpu6809Constants.InterruptClockStages;
    }
    public void SetNmi(bool active)
    {
        if (_nmiInput == active) return;
        _nmiInput = active;
        _interruptClockStages = Cpu6809Constants.InterruptClockStages;
    }
    private bool _nmiLevel;
    private bool _nmiPending;
    private bool _stackInitialized;
    private bool _sync;
    private bool _cwai;
    private bool _freeRun;
    private int _indexedCycles;
    private int _pendingPage;
    private ushort _wordResult;
    private byte _immediateStoreFlags = Cpu6809Constants.Negative;
    private ushort D { get => (ushort)(A << Cpu6809Constants.ByteBits | B); set { A = (byte)(value >> Cpu6809Constants.ByteBits); B = (byte)value; } }

    public void Reset()
    {
        AbandonPortable6809Continuation();
        _portable6809ReplayPost = false;
        if (_resetInput || _haltInput) { _resetLatched = true; return; }
        _resetSequence = true;
        try { ResetSequence(); }
        catch (ResetAcceptedException) { }
        finally { _resetSequence = false; }
    }

    private void ResetSequence()
    {
        // A retained physical RESET has already spent its assertion cycle.
        // Figure 6, note 3: three FFFE cycles remain after its release.
        var internalCycles = _resetLatched ? Cpu6809Constants.ResetReleaseInternalCycles : Cpu6809Constants.ResetInternalCycles;
        _resetLatched = _haltAcknowledged = false;
        _interruptsInhibited = true;
        SetBusStatus(false, false);
        CC |= Cpu6809Constants.IrqMask | Cpu6809Constants.FirqMask;
        DP = 0;
        _nmiPending = _stackInitialized = _sync = _cwai = _freeRun = false;
        _nmiLevel = _nmiInput;
        _nmiClocked = _nmiInput;
        _irqClocked = _irqSampled = false;
        _firqClocked = _firqSampled = false;
        _interruptClockStages = 0;
        _pendingPage = 0;
        _immediateStoreFlags = Cpu6809Constants.Negative;
        var start = _processorCycles;
        for (var cycle = 0; cycle < internalCycles; cycle++)
            ProcessorCycle(address: Cpu6809Constants.ResetVector);
        PC = ReadVector(Cpu6809Constants.ResetVector);
        Pad(start, internalCycles + Cpu6809Constants.ResetVectorAndRecoveryCycles);
    }

    public void Step()
    {
        ObjectDisposedException.ThrowIf(_portable6809Disposed, this);
        try
        {
            if (_portable6809Enabled) RunPortable6809Instruction();
            else StepInstruction();
        }
        catch (ResetAcceptedException) { }
        finally
        {
            _portable6809ReplayPost = false;
            AbandonPortable6809Continuation();
        }
    }

    private void StepInstruction()
    {
        if (HoldResetAtBoundary()) return;
        if (HoldAtInstructionBoundary()) return;
        var start = _processorCycles;
        if (_freeRun) { Fetch(); return; }
        if (_pendingPage == 0 && ServiceInterrupt()) return;
        if (_sync || _cwai) { GrantDma(); ClockBusCycle(); return; }
        _indexedCycles = 0;
        var opcode = Fetch();
        var page = _pendingPage;
        var prefixes = 0;
        while (opcode is Cpu6809Constants.FirstPrefix or Cpu6809Constants.SecondPrefix)
        {
            if (page == 0) page = opcode;
            if (++prefixes == Cpu6809Constants.AddressSpaceSize) { _pendingPage = page; return; }
            opcode = Fetch();
        }
        _pendingPage = 0;
        var cycles = Execute(opcode, page);
        RememberStoreFlags(opcode, page);
        Pad(start, cycles + _indexedCycles + prefixes - (page == 0 ? 0 : 1));
    }

    private void Tick()
    {
        ProcessorCycle();
    }
    private byte Read(ushort address) { ProcessorCycle(true, address); return _bus.Read(address); }
    private void Write(ushort address, byte value) { ProcessorCycle(true, address, false, value); _bus.Write(address, value); }
    private byte Fetch()
    {
        if (_portable6809ReplayPost)
        {
            _portable6809ReplayPost = false;
            return _portable6809Post;
        }
        return Read(PC++);
    }
    private ushort FetchWord() { var high = Fetch(); return (ushort)(high << Cpu6809Constants.ByteBits | Fetch()); }
    private ushort ReadWord(ushort address) { var high = Read(address); return (ushort)(high << Cpu6809Constants.ByteBits | Read((ushort)(address + 1))); }
    private ushort ReadVector(ushort address)
    {
        if (_resetSequence && address == Cpu6809Constants.ResetVector)
        {
            // Figure 9: no interrupt is latched before RESET acknowledge (BS high).
            // A pre-existing NMI level is not a fresh edge after this acknowledge.
            _nmiClocked = _nmiLevel = _nmiInput;
            _interruptClockStages = Cpu6809Constants.InterruptClockStages;
            _interruptsInhibited = false;
        }
        SetBusStatus(false, true);
        var value = ReadWord(address);
        SetBusStatus(false, false);
        return value;
    }
    private void WriteWord(ushort address, ushort value) { Write(address, (byte)(value >> Cpu6809Constants.ByteBits)); Write((ushort)(address + 1), (byte)value); }
    private void Pad(long start, int cycles) { while (_processorCycles - start < cycles) Tick(); }
    private void Idle(int cycles = 1) { for (var cycle = 0; cycle < cycles; cycle++) Tick(); }
    private bool IsSet(byte flag) => (CC & flag) != 0;
    private void Flag(byte flag, bool set) => CC = set ? (byte)(CC | flag) : (byte)(CC & ~flag);
    private byte Nz(byte value) { Flag(Cpu6809Constants.Negative, (value & Cpu6809Constants.ByteSign) != 0); Flag(Cpu6809Constants.Zero, value == 0); return value; }
    private ushort Nz(ushort value) { Flag(Cpu6809Constants.Negative, (value & Cpu6809Constants.WordSign) != 0); Flag(Cpu6809Constants.Zero, value == 0); return value; }
    private byte Load(byte value) { Flag(Cpu6809Constants.Overflow, false); return Nz(value); }
    private ushort Load(ushort value) { Flag(Cpu6809Constants.Overflow, false); return Nz(value); }
    private static Exception Illegal(byte opcode) => new NotSupportedException(opcode.ToString(Cpu6809Constants.OpcodeFormat, CultureInfo.InvariantCulture));
}
