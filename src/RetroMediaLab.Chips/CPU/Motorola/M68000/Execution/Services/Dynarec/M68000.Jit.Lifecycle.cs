using System.Diagnostics;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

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

    private void RunCore(uint cycles, bool forceNative)
    {
        lock (_portableGate)
        {
            EnsurePortableAlive();
            bool previous = _portableRequested;
            _portableRequested = forceNative || _useDynamicBlocks;
            _portableRunDepth++;
            try { RunInterpreted(cycles); }
            finally
            {
                _portableRequested = previous;
                _portableRunDepth--;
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
            _portableRequested = previous || forceNative || _useDynamicBlocks;
            _portableRunDepth++;
            try { SetIrqDelayCore(level); }
            finally
            {
                _portableRequested = previous;
                _portableRunDepth--;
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
        if (_portableExecutionDepth != 0 || !Native.Platform.IsSupported)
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
        try { _portableFrontend.ExecuteBody(); }
        finally
        {
            _portableExecutionDepth--;
            JitScratch(N.Temporary.Point) = (uint)N.Point.None;
            GetJitKey();
            if (_portableDisposePending && _portableRunDepth == 0 && _portableExecutionDepth == 0)
                CompletePortableDisposal();
        }
    }

    private void CompletePortableDisposal()
    {
        if (_portableDisposed) return;
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _portableFrontend = null;
            _portableDisposed = true;
            _portableDisposePending = false;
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
                _portableFrontend?.RequestStop();
                return;
            }
            CompletePortableDisposal();
        }
    }
}
