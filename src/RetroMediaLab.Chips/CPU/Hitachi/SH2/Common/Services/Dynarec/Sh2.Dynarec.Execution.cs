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
                try { ExecutePortableLoop(); }
                finally { frontend.EndBatch(); }
            }
            finally { _portableStatePointer = 0; }
        }
    }
    private void ExecutePortableLoop()
    {
        ulong end = _executionEnd;
        ReadOnlyMemory<byte> fetchMemory = default;
        uint fetchStart = 0, fetchVersion = 0;
        int mappedWait = 0;
        while (Cycles < end && !_portableDisposePending)
        {
            if (_irqLevel != 0 && (_irqLevel == 16 || _irqLevel > SR.I) && _branch == 0 && ID == 0)
            { interrupt((uint)_irqLevel, (uint)_irqVector); Sleeping = false; step(5); }
            if (Sleeping) { if (ConsumeExecutionStop()) break; step((int)(end > Cycles ? end - Cycles : 0)); break; }
            if (ObserveInstructions && ObserveBeforeInstruction()) continue;
            ID = 0;
            if ((PC & 1) != 0) { addressErrorCPU(); step(5); continue; }
            uint instructionAddress = unchecked(PC - 4);
            ushort opcode;
            int fetchWait;
            uint offset = unchecked(instructionAddress - fetchStart);
            if (fetchMemory.Length >= 2 && offset <= (uint)(fetchMemory.Length - 2) && fetchVersion == _bus.FetchMapVersion)
            {
                opcode = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(fetchMemory.Span.Slice((int)offset, 2));
                fetchWait = mappedWait;
            }
            else if (_bus.TryMapFetch(instructionAddress, out fetchMemory, out fetchStart, out mappedWait))
            {
                fetchVersion = _bus.FetchMapVersion;
                opcode = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(fetchMemory.Span.Slice((int)(instructionAddress - fetchStart), 2));
                fetchWait = mappedWait;
            }
            else opcode = _bus.Fetch16(instructionAddress, out fetchWait);
            step(fetchWait + 1);
            if (_readWaitBus is not null && WaitForRead(opcode))
            {
                if (ConsumeExecutionStop()) break;
                continue;
            }
            _portableFrontend!.ExecuteBody(opcode, instructionAddress);
            if (_portableDisposePending) break;
            bool completed = CompleteInstruction();
            if (ObserveInstructions) _instructionObserver!.AfterInstruction(instructionAddress, unchecked(PC - 4));
            if (!completed) break;
        }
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
