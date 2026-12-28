using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Threading;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

[System.Runtime.CompilerServices.InlineArray(Sh2CompilationConstants.RegisterCount)]
internal struct Sh2GeneralRegisters
{
    internal uint First;
}

/// <summary>SH-2 integer interpreter. Owns CPU state, borrows its bus; no host thread or machine dependencies.</summary>
internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    private readonly TBus _bus;
    private readonly ISh2ReadWaitBus? _readWaitBus;
    private Sh2GeneralRegisters _registers;
    public Span<uint> R => _registers;
    private uint PC, PPC, GBR, VBR, PR, ID, ET;
    private long MAC;
    private int _branch, _irqLevel, _irqVector;
    private Status SR;
    private int _executionRequests;
    internal bool ExecutionStopped { get; private set; }
    private ulong _executionEnd;
    private readonly bool _deferClockUpdates;
    private int _pendingBusClocks;
    private ulong _busDeadline;
    public bool AccelerateIdleLoops { get; set; } = true;
    private uint _pollingEpoch;
    public uint PollingEpoch
    {
        get => _pollingEpoch;
        private set => _pollingEpoch = value;
    }
    private ulong _cycles;
    public ulong Cycles
    {
        get => _cycles;
        private set => _cycles = value;
    }
    public uint ProgramCounter { get => unchecked(PC - 4); set { PC = unchecked(value + 4); _branch = 0; } }
    public uint StatusRegister { get => SR; set => SR = value; }
    public uint VectorBase { get => VBR; set => VBR = value; }
    public uint GlobalBase { get => GBR; set => GBR = value; }
    public uint ProcedureRegister { get => PR; set => PR = value; }
    public ulong MultiplyAccumulator { get => unchecked((ulong)MAC); set => MAC = unchecked((long)value); }
    public bool Sleeping { get; private set; }
    public bool InterruptReady => _irqLevel == 16 || _irqLevel > SR.I;
    /// <summary>Finish the current instruction, then return the remaining slice to the bus owner.</summary>
    public void YieldExecution() => Interlocked.Or(ref _executionRequests, Sh2ExecutionConstants.Yield);
    /// <summary>May be requested from another thread; the owner stops after a complete instruction.</summary>
    public void RequestExecutionExit() => Interlocked.Or(ref _executionRequests, Sh2ExecutionConstants.Stop);
    public void Idle(int clocks) { if (clocks > 0) step(clocks); SynchronizeBusClock(); }
    public Sh2(TBus bus) { ArgumentNullException.ThrowIfNull(bus); _bus = bus; _readWaitBus = bus is ISh2ReadWaitBus wait && wait.ReadWaitEnabled ? wait : null; _instructionObserver = bus as ISh2InstructionObserver; _deferClockUpdates = bus.DeferClockUpdates; _busDeadline = bus.NextEventCycle; }
    public void Reset(bool warm = false) => Reset(warm, 0);
    /// <summary>Reset architectural state while preserving the SoC's clock domain when requested by its owner.</summary>
    public void Reset(bool warm, ulong clock)
    {
        ClearCodeCache(); _pendingBusClocks = 0; _busDeadline = _bus.NextEventCycle; R.Clear(); SR = 0xf0; VBR = GBR = PR = ID = ET = PPC = 0; MAC = 0;
        _branch = _irqLevel = _irqVector = 0; Sleeping = false;
        Interlocked.Exchange(ref _executionRequests, 0); ExecutionStopped = false;
        Cycles = clock; PollingEpoch = 0;
        PC = unchecked(_bus.Read32(warm ? 8u : 0u) + 4); R[15] = _bus.Read32(warm ? 12u : 4u);
    }
    public void SetInterrupt(int level, int vector)
    {
        if ((uint)level > 16 || (uint)vector > 255) throw new ArgumentOutOfRangeException(nameof(level));
        _irqLevel = level; _irqVector = vector;
        if (level > SR.I && (_bus is not ISh2PowerControlBus power || power.CanResumeExecution)) Sleeping = false;
    }
    public virtual int Execute(int budget) => ExecuteSelected(budget);
    private struct FetchWindow
    {
        internal ReadOnlyMemory<byte> Memory;
        internal uint Start, Version;
        internal int Wait;
        internal bool NativeWords;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private ushort ReadInstruction(ref FetchWindow fetch, uint address, out int wait)
    {
        uint offset = unchecked(address - fetch.Start);
        if (fetch.Memory.Length < sizeof(ushort) || offset > (uint)(fetch.Memory.Length - sizeof(ushort))
            || fetch.Version != _bus.FetchMapVersion)
            return MapInstruction(ref fetch, address, out wait);

        wait = fetch.Wait;
        ReadOnlySpan<byte> word = fetch.Memory.Span.Slice((int)offset, sizeof(ushort));
        return fetch.NativeWords ? BitConverter.ToUInt16(word)
            : System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(word);
    }

    private ushort MapInstruction(ref FetchWindow fetch, uint address, out int wait)
    {
        fetch = default;
        if (_bus.TryMapInstructionWords(address, out fetch.Memory, out fetch.Start))
            fetch.NativeWords = true;
        else if (!_bus.TryMapFetch(address, out fetch.Memory, out fetch.Start, out fetch.Wait))
        {
            fetch = default;
            return _bus.Fetch16(address, out wait);
        }

        fetch.Version = _bus.FetchMapVersion;
        int offset = checked((int)(address - fetch.Start));
        wait = fetch.Wait;
        ReadOnlySpan<byte> word = fetch.Memory.Span.Slice(offset, sizeof(ushort));
        return fetch.NativeWords ? BitConverter.ToUInt16(word)
            : System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(word);
    }

    private void ExecuteLoop()
    {
        ulong end = _executionEnd;
        FetchWindow fetch = default;
        while (Cycles < end)
        {
            if (_irqLevel != 0 && (_irqLevel == 16 || _irqLevel > SR.I) && _branch == 0 && ID == 0)
            { interrupt((uint)_irqLevel, (uint)_irqVector); Sleeping = false; step(5); }
            if (Sleeping) { if (ConsumeExecutionStop()) break; step((int)(end > Cycles ? end - Cycles : 0)); break; }
            if (ObserveInstructions && ObserveBeforeInstruction()) continue;
            ID = 0;
            if ((PC & 1) != 0) { addressErrorCPU(); step(5); continue; }
            uint instructionAddress = unchecked(PC - 4);
            ushort opcode = ReadInstruction(ref fetch, instructionAddress, out int fetchWait);
            if (TryRunWaitLoop(in fetch, instructionAddress, opcode)) continue;
            byte type = Sh2OpcodeTable.Types[opcode];
            step(fetchWait + Sh2InstructionSet.InstructionClocks(type));
            if (_readWaitBus is not null && WaitForRead(opcode))
            {
                if (ConsumeExecutionStop()) break;
                continue;
            }
            ExecuteOpcode(opcode, type);
            bool completed = CompleteInstruction();
            if (ObserveInstructions) _instructionObserver!.AfterInstruction(instructionAddress, unchecked(PC - 4));
            if (!completed) break;
        }
    }
    private uint SP { get => R[15]; set => R[15] = value; }
    private uint IdleIterations(uint maximum, int loopClocks)
    {
        if (!AccelerateIdleLoops || ObserveInstructions || Cycles >= _executionEnd || InterruptReady) return 0;
        ulong untilEvent = _deferClockUpdates ? (_busDeadline > Cycles ? _busDeadline - Cycles : 0) : (ulong)Math.Max(0, _bus.CyclesUntilEvent);
        ulong clocks = Math.Min(_executionEnd - Cycles, untilEvent);
        return (uint)Math.Min(maximum, clocks / (uint)loopClocks);
    }
    private uint MACH { get => unchecked((uint)(MAC >> 32)); set => MAC = unchecked((long)((ulong)value << 32 | (uint)MAC)); }
    private uint MACL { get => unchecked((uint)MAC); set => MAC = unchecked((long)((ulong)MAC & 0xffffffff00000000UL | value)); }
    private void step(int clocks)
    {
        Cycles += (uint)clocks;
        if (!_deferClockUpdates) { _bus.AdvanceCycles(clocks); return; }
        _pendingBusClocks += clocks;
        if (Cycles >= _busDeadline) SynchronizeBusClock();
    }
    public void SynchronizeBusClock()
    {
        if (_pendingBusClocks != 0) { int elapsed = _pendingBusClocks; _pendingBusClocks = 0; _bus.AdvanceCycles(elapsed); }
        _busDeadline = _bus.NextEventCycle;
    }
    private uint readByte(long address) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, false)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); uint value = _bus.Read8(a); if (timed) _busDeadline = _bus.NextEventCycle; return value; }
    private uint readWord(long address) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, false)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); uint value = _bus.Read16(a); if (timed) _busDeadline = _bus.NextEventCycle; return value; }
    private uint readLong(long address) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, false)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); uint value = _bus.Read32(a); if (timed) _busDeadline = _bus.NextEventCycle; return value; }
    private void writeByte(long address, long value) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, true)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); _bus.Write8(a, unchecked((byte)value)); if (timed) _busDeadline = _bus.NextEventCycle; }
    private void writeWord(long address, long value) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, true)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); _bus.Write16(a, unchecked((ushort)value)); if (timed) _busDeadline = _bus.NextEventCycle; }
    private void writeLong(long address, long value) { uint a = unchecked((uint)address); step(_bus.WaitStates(a, true)); bool timed = _bus.IsTimedAccess(a); if (timed) SynchronizeBusClock(); _bus.Write32(a, unchecked((uint)value)); if (timed) _busDeadline = _bus.NextEventCycle; }
    private bool inDelaySlot() => _branch == 2;
    private void branch(long address, int extraClocks = 1) { PPC = unchecked((uint)address); _branch = 2; step(extraClocks); }
    private void delaySlot(long address) { PPC = unchecked((uint)address); _branch = 1; step(Sh2ExecutionConstants.DelayedBranchExtraClocks); }
    private void jump(uint address) { PC = address; _branch = 0; }
    private void push(uint data) { SP = unchecked(SP - 4); writeLong(SP, data); }
    private void interrupt(uint level, uint vector)
    {
        vector = unchecked((uint)_bus.ResolveInterruptVector((int)level, (int)vector));
        push(SR); push(unchecked(PC - 4)); jump(unchecked(readLong(VBR + vector * 4) + 4));
        SR.I = Math.Min(level, 15);
        _bus.AcknowledgeInterrupt((int)level, (int)vector);
    }
    private void addressErrorCPU() { SP &= 0xfffffffc; push(SR); push(unchecked(PC - 4)); jump(unchecked(readLong(VBR + 36) + 4)); }
    private void illegalInstruction()
    {
        if (inDelaySlot()) { illegalSlotInstruction(); return; }
        if (_bus is ISh2UnhandledInstructionBus handler)
        {
            SynchronizeBusClock();
            if (handler.TryHandleUnhandledInstruction(unchecked(PC - 4)))
            {
                // The handler supplied the next architectural PC. Prevent the ordinary
                // completion path from advancing it a second time.
                _branch = 2;
                PPC = PC;
                return;
            }
        }
        push(SR);
        push(unchecked(PC - 4));
        PC = unchecked(readLong(VBR + 16) + 4);
        _branch = 2;
        PPC = PC;
    }
    private void illegalSlotInstruction() { push(SR); push(unchecked(PPC - 4)); PPC = unchecked(readLong(VBR + 24) + 4); _branch = 2; }
    private static uint B(bool value) => value ? 1u : 0u;
    private static uint B(uint value) => value;
    private static uint B(long value) => unchecked((uint)value);
    private struct Status
    {
        private uint _value;
        public uint T { readonly get => _value & 1; set => _value = (_value & ~1u) | (value & 1); }
        public uint S { readonly get => (_value >> 1) & 1; set => _value = (_value & ~2u) | ((value & 1) << 1); }
        public uint I { readonly get => (_value >> 4) & 15; set => _value = (_value & ~0xf0u) | ((value & 15) << 4); }
        public uint Q { readonly get => (_value >> 8) & 1; set => _value = (_value & ~0x100u) | ((value & 1) << 8); }
        public uint M { readonly get => (_value >> 9) & 1; set => _value = (_value & ~0x200u) | ((value & 1) << 9); }
        public static implicit operator uint(Status value) => value._value;
        public static implicit operator Status(uint value) => new() { _value = value & 0x3f3 };
    }
}
