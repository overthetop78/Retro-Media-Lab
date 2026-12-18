using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend : J.IFrontend, IDisposable
{
    private static readonly J.MemoryLayout[] Layouts =
    [
        new(N.VirtualSpace, 32, N.DependencyPageShift, false),
        new(N.CodeSpace, 32, N.DependencyPageShift, false)
    ];
    private readonly Sh4RecompilerDriver _driver;
    private readonly Sh4Context _context;
    private readonly J.CompilationPool.Lease _lease;
    private J.ExecutionEngine? _engine;
    private int _ownerThread = Environment.CurrentManagedThreadId;
    private bool _running;
    private bool _disposed;

    internal Sh4PortableFrontend(Sh4RecompilerDriver driver)
    {
        _driver = driver;
        _context = driver.Context;
        _lease = J.CompilationPool.Acquire();
        bool adopted = false;
        try
        {
            _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                    J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), Layouts);
            RefreshControlKey();
            adopted = true;
        }
        finally
        {
            if (!adopted)
            {
                try { _engine?.Dispose(); }
                finally
                {
                    try { ReleaseCodePages(unmap: false); }
                    finally
                    {
                        try { ReleaseRamViews(unmap: false); }
                        finally { _lease.Dispose(); }
                    }
                }
            }
        }
    }

    private void EnsureOwner()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int thread = Environment.CurrentManagedThreadId;
        if (thread == _ownerThread) return;
        if (_running) throw new InvalidOperationException(N.StateError);
        _engine!.TransferOwnership();
        _ownerThread = thread;
    }

    internal J.ExecutionResult RunSlice()
    {
        EnsureOwner();
        if (_running) throw new InvalidOperationException(N.StateError);
        uint budget = _context.CycleCounter > 0 ? (uint)_context.CycleCounter : 0;
        if (budget == 0) return new(0, J.Exit.Budget);
        _running = true;
        try { return _engine!.Run(budget); }
        finally { _running = false; }
    }

    internal void RequestStop() => _engine?.RequestStop();
    internal void Invalidate()
    {
        EnsureOwner();
        _engine!.InvalidateCode();
        ReleaseRamViews(unmap: true);
    }

    public J.FrontendContract Contract => new(new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
    public nint StatePointer => (nint)_context.NativeAddress;
    public int StateBytes => Sh4ContextLayout.Size;
    public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
    public J.StepResult HandleInterrupts() => new(0, J.Exit.Stopped, true);
    public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);
    public J.CaptureResult Capture(J.Key key) => _driver.CapturePortableIR(key);

    public J.StepResult InterpretInstruction()
    {
        uint cycles = _driver.ExecutePortableColdStep();
        RefreshControlKey();
        return new(cycles, _driver.Mmu.Enabled ? J.Exit.Stopped : J.Exit.Dispatch, true);
    }

    public void Dispose()
    {
        if (_disposed) return;
        EnsureOwner();
        if (_running) throw new InvalidOperationException(N.StateError);
        try { _engine?.Dispose(); }
        finally
        {
            try { ReleaseCodePages(unmap: false); }
            finally
            {
                try { ReleaseRamViews(unmap: false); }
                finally
                {
                    try { _lease.Dispose(); }
                    finally { _engine = null; _disposed = true; }
                }
            }
        }
    }
}
