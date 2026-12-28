using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Threading;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> : IDisposable where TBus : Contracts.ISh2Bus
{
    private readonly object _portableGate = new();
    private PortableFrontend? _portableFrontend;
    private bool _portableExecuting;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    private bool _useDynarec;
    private int _compiledBlockCacheCapacity = Sh2CompilationConstants.MaximumBindings;
    public bool UseDynarec
    {
        get => _useDynarec;
        set
        {
            lock (_portableGate)
            {
                ObjectDisposedException.ThrowIf(_portableDisposed, this);
                if (_portableExecuting) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                if (value) _ = Dynarec.HostTarget.Current;
                _useDynarec = value;
            }
        }
    }
    public int CompiledBlockCacheCapacity
    {
        get => _compiledBlockCacheCapacity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            lock (_portableGate)
            {
                ObjectDisposedException.ThrowIf(_portableDisposed, this);
                if (_portableExecuting) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                if (value == _compiledBlockCacheCapacity) return;
                _portableFrontend?.Dispose();
                _portableFrontend = null;
                _compiledBlockCacheCapacity = value;
            }
        }
    }
    public void ClearCodeCache()
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            _portableFrontend?.Invalidate();
        }
    }
    private int ExecuteSelected(int budget)
    {
        if (budget <= 0) return 0;
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed, this);
            if (StopBeforeExecution()) return 0;
            bool parentExecuting = _portableExecuting;
            _portableExecuting = true;
            try
            {
                SynchronizeBusClock();
                ulong start = Cycles;
                _executionEnd = unchecked(start + (uint)budget);
                try
                {
                    if (_useDynarec && !parentExecuting) ExecutePortableBatch();
                    else ExecuteLoop();
                }
                finally { SynchronizeBusClock(); }
                return checked((int)(Cycles - start));
            }
            finally
            {
                _portableExecuting = parentExecuting;
                if (!parentExecuting && ExecutionStopped)
                    Interlocked.And(ref _executionRequests, ~Sh2ExecutionConstants.Stop);
                if (!parentExecuting && _portableDisposePending) ClosePortable();
            }
        }
    }
    private unsafe void ExecutePortableBatch()
    {
        PortableStateLayout layout = PortableStateLayout.For(this);
        fixed (uint* anchor = &PC)
        {
            _portableStatePointer = (nint)((byte*)anchor + layout.MinimumRelativeOffset);
            try
            {
                PortableFrontend frontend = _portableFrontend ??= new PortableFrontend(this);
                frontend.BeginBatch();
                try { frontend.ExecuteSequence(); }
                finally { frontend.EndBatch(); }
            }
            finally { _portableStatePointer = 0; }
        }
    }
    private bool PrepareInstruction(ref FetchWindow fetch)
    {
        ulong end = _executionEnd;
        while (Cycles < end && !_portableDisposePending)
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
            ulong start = Cycles;
            step(fetchWait + Sh2InstructionSet.InstructionClocks(Sh2OpcodeTable.Types[opcode]));
            if (_readWaitBus is not null && WaitForRead(opcode))
            {
                if (ConsumeExecutionStop()) break;
                continue;
            }
            _portableOpcode = opcode;
            _portableWords = opcode;
            _portableLength = 1;
            bool complete = true;
            if (!fetch.Memory.IsEmpty && fetch.Wait >= 0 && _branch == 0 && _deferClockUpdates && Cycles < end
                && Cycles < _busDeadline
                && (Sh2InstructionSet.IsRegisterOperation(opcode) || Sh2InstructionSet.IsDelayedBranch(opcode)))
                complete = PrepareSequence(in fetch, instructionAddress, opcode);
            _portableFetchAddress = unchecked(instructionAddress +
                (uint)(_portableLength - 1) * Sh2CompilationConstants.InstructionBytes);
            _portablePoint = (uint)Sh2CompilationConstants.Point.Execute;
            if (_chainEnabled != 0 && complete && Cycles < end && Cycles < _busDeadline
                && start < Cycles && Cycles - start <= (uint)_pendingBusClocks)
                _portableFrontend!.Remember(in fetch, instructionAddress, opcode, Cycles - start);
            return true;
        }
        return false;
    }
    // A shortened prefix is executable now, but must never become the preferred
    // entry for the same address in a later slice with a larger budget.
    private bool PrepareSequence(in FetchWindow fetch, uint address, ushort first)
    {
        if (ObserveInstructions || InterruptReady || Volatile.Read(ref _executionRequests) != 0
            || fetch.Version != _bus.FetchMapVersion) return false;
        // The first fetch has already been charged. Leave the event itself to the
        // ordinary instruction path so that its precise state remains observable.
        ulong available = Math.Min(_executionEnd - Cycles, _busDeadline - Cycles - 1);
        ReadOnlySpan<ushort> code = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ushort>(
            fetch.Memory.Span[(int)(address - fetch.Start)..]);
        int limit = Math.Min(Sh2CompilationConstants.WordsPerKey, code.Length);
        ulong words = first;
        int length = 1;
        ulong extra = 0;
        ushort previous = first;
        bool complete = true;
        while (length < limit)
        {
            ushort next = code[length];
            if (!fetch.NativeWords && BitConverter.IsLittleEndian)
                next = System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(next);
            if (AccelerateIdleLoops && (next == Sh2ExecutionConstants.BranchToPrevious
                || (next == Sh2CompilationConstants.DtLoopOpcode
                    && Sh2InstructionSet.Decode(previous) == Enums.Sh2InstructionKind.Dt))) break;

            bool slot = Sh2InstructionSet.IsDelayedBranch(previous);
            bool terminal = !Sh2InstructionSet.IsRegisterOperation(next);
            if (slot)
            {
                if (terminal || Sh2InstructionSet.Decode(next) == Enums.Sh2InstructionKind.Dt) break;
            }
            else if (terminal && !Sh2InstructionSet.IsSequenceEnd(next, _readWaitBus is not null,
                fetch.NativeWords && AccelerateIdleLoops)) break;

            // Reserve the taken path for a delayed branch. Only the emitted
            // branch charges it, and only if the condition is actually true.
            ulong cost = (uint)fetch.Wait + (ulong)Sh2InstructionSet.InstructionClocks(Sh2OpcodeTable.Types[next]);
            ulong reserve = slot ? (uint)Sh2ExecutionConstants.DelayedBranchExtraClocks : 0u;
            if (extra + cost + reserve > available)
            {
                complete = false;
                break;
            }
            words |= (ulong)next << (length * Sh2CompilationConstants.OpcodeBits);
            extra += cost;
            length++;
            if (slot || (terminal && !Sh2InstructionSet.IsDelayedBranch(next))) break;
            previous = next;
        }
        if (length == 1) return complete;
        if (!_portableFrontend!.TryIdentifySequence(words, out uint id)) return false;
        _portableOpcode = id;
        _portableWords = words;
        _portableLength = length;
        step(checked((int)extra));
        return complete;
    }

    public void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (_portableExecuting)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _portableFrontend?.Dispose();
            _portableFrontend = null;
        }
    }

    public void Dispose()
    {
        lock (_portableGate)
        {
            if (_portableDisposed) return;
            if (_portableExecuting)
            {
                _portableDisposePending = true;
                _portableFrontend?.RequestStop();
                return;
            }
            ClosePortable();
        }
    }
    private void ClosePortable()
    {
        _portableFrontend?.Dispose();
        _portableFrontend = null;
        _portableDisposePending = false;
        _portableDisposed = true;
    }
}
