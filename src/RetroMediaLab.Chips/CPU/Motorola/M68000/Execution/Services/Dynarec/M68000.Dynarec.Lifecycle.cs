using System.Diagnostics;
using System.Threading;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> : IDisposable where TBus : class, ICpu68000Bus
{
    private readonly object _portableGate = new();
    private PortableFrontend? _portableFrontend;
    private bool _portableRequested;
    private bool _portableDisposePending;
    private bool _portableDisposed;
    private bool _useDynamicBlocks;
    private int _portableRunDepth;
    private ref int _executionExitRequested
        => ref System.Runtime.CompilerServices.Unsafe.As<uint, int>(ref JitScratch(M68000NativeConstants.Temporary.ExitRequested));
    private int _portableExecutionDepth;
    private long _portableNestedCold;
    private long _portableNestedDelayedCold;
    private long _portableNestedColdTicks;

    public bool UseDynamicBlocks
    {
        get { lock (_portableGate) return _useDynamicBlocks; }
        set
        {
            lock (_portableGate)
            {
                EnsurePortableAlive();
                _useDynamicBlocks = value;
            }
        }
    }

    private void EnsurePortableAlive()
        => ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);

    public void Run(uint cycles) => RunCore(cycles, forceNative: false);
    public void RunNative(uint cycles) => RunCore(cycles, forceNative: true);
    public void RunDynamic(uint cycles) => RunCore(cycles, forceNative: true);

    /// <summary>Requests a return after the current complete instruction, without consuming the remaining budget.</summary>
    public void RequestExecutionExit() => Interlocked.Exchange(ref _executionExitRequested, 1);

    private void RunCore(uint cycles, bool forceNative)
    {
        lock (_portableGate)
        {
            EnsurePortableAlive();
            bool previous = _portableRequested;
            if (forceNative || _useDynamicBlocks) _ = Dynarec.HostTarget.Current;
            _portableRequested = forceNative || _useDynamicBlocks;
            _portableRunDepth++;
            try { RunToDeadline(cycles); }
            finally
            {
                _portableRequested = previous;
                _portableRunDepth--;
                if (_portableRunDepth == 0 && Volatile.Read(ref _executionExitRequested) != 0)
                    Interlocked.Exchange(ref _executionExitRequested, 0);
                if (_portableDisposePending && _portableRunDepth == 0 && _portableExecutionDepth == 0)
                    CompletePortableDisposal();
            }
        }
    }

    public void SetIrqDelay(uint level) => RunDelayedIrq(level, forceNative: false);
    public void SetIrqDelayNative(uint level) => RunDelayedIrq(level, forceNative: true);

    private void RunDelayedIrq(uint level, bool forceNative)
    {
        lock (_portableGate)
        {
            EnsurePortableAlive();
            bool previous = _portableRequested;
            if (previous || forceNative || _useDynamicBlocks) _ = Dynarec.HostTarget.Current;
            _portableRequested = previous || forceNative || _useDynamicBlocks;
            _portableRunDepth++;
            try { SetIrqDelayCore(level); }
            finally
            {
                _portableRequested = previous;
                _portableRunDepth--;
                if (_portableRunDepth == 0 && Volatile.Read(ref _executionExitRequested) != 0)
                    Interlocked.Exchange(ref _executionExitRequested, 0);
                if (_portableDisposePending && _portableRunDepth == 0 && _portableExecutionDepth == 0)
                    CompletePortableDisposal();
            }
        }
    }

    private void ExecuteInstruction()
    {
        if (!_portableRequested)
        {
            ExecuteInstructionInterpreted();
            return;
        }
        if (_portableExecutionDepth != 0)
        {
            _portableNestedCold++;
            if (_irqLatency) _portableNestedDelayedCold++;
            RecordPortableCold((ushort)REG_IR);
            long started = _portableProfiling ? Stopwatch.GetTimestamp() : 0;
            try { ExecuteInstructionInterpreted(); }
            finally
            {
                if (_portableProfiling) _portableNestedColdTicks += Stopwatch.GetTimestamp() - started;
            }
            return;
        }

        PrepareJitInstruction();
        _portableFrontend ??= new PortableFrontend(this);
        _portableExecutionDepth++;
        try { _portableFrontend.ExecuteSlice(_irqLatency ? 0u : _state.cycle_end); }
        finally
        {
            _portableExecutionDepth--;
            JitScratch(M68000NativeConstants.Temporary.Point) = (uint)M68000NativeConstants.Point.None;
            GetJitKey();
            if (_portableDisposePending && _portableRunDepth == 0 && _portableExecutionDepth == 0)
                CompletePortableDisposal();
        }
    }

    private void CompletePortableDisposal()
    {
        if (_portableDisposed) return;
        _portableFrontend?.Dispose();
        _portableFrontend = null;
        _portableDisposed = true;
        _portableDisposePending = false;
    }

    /// <summary>Releases native resources on their owner thread while retaining registers and bus connections.</summary>
    public void ReleaseExecutionResources()
    {
        lock (_portableGate)
        {
            EnsurePortableAlive();
            if (_portableRunDepth != 0 || _portableExecutionDepth != 0)
                throw new InvalidOperationException(M68000NativeConstants.StateError);
            _portableFrontend?.Dispose();
            _portableFrontend = null;
        }
    }

    public void Dispose()
    {
        lock (_portableGate)
        {
            if (_portableDisposed || _portableDisposePending) return;
            _portableDisposePending = true;
            if (_portableRunDepth != 0 || _portableExecutionDepth != 0)
            {
                RequestExecutionExit();
                _portableFrontend?.RequestStop();
                return;
            }
            CompletePortableDisposal();
        }
    }
}
