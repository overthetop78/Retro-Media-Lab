using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend : Dynarec.IRegionFrontend, IDisposable
{
    private static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
        new Guid(Sh4CompilationConstants.FrontendId), Sh4CompilationConstants.FrontendRevision,
        Sh4CompilationConstants.StateRevision, Sh4CompilationConstants.HelperRevision);
    private readonly Sh4RecompilerDriver _driver;
    private readonly Sh4Context _context;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private BorrowedState? _state;
    private ServiceOwner? _serviceOwner;
    private Dynarec.ExecutionStorage? _execution;
    private Dynarec.ServiceSet? _services;
    private Dynarec.NativeRuntime? _runtime;
    private readonly Dictionary<Dynarec.TranslationLocation, Dynarec.CodeDependency[]> _compiled = [];
    private readonly Queue<Dynarec.TranslationLocation> _compileOrder = [];
    private bool _running;
    private bool _disposed;

    internal Sh4PortableFrontend(Sh4RecompilerDriver driver)
    {
        _driver = driver;
        _context = driver.Context;
        try
        {
            _state = new((nint)_context.NativeAddress);
            _serviceOwner = new(this);
            _execution = new();
            AttachMemory(new(_execution,
            [
                new(Sh4CompilationConstants.VirtualSpace, 32, Sh4CompilationConstants.DependencyPageShift),
                new(Sh4CompilationConstants.CodeSpace, 32, Sh4CompilationConstants.DependencyPageShift),
                new(Sh4CompilationConstants.ContinuationCodeSpace, 64, Sh4CompilationConstants.DependencyPageShift)
            ]));
            _services = CreateServices();
            _runtime = new(_execution, _memory!, _services, this, Dynarec.CreateBackend(),
                new(32, 1), Sh4CompilationConstants.ArenaBytes, true, true);
            RefreshControlKey();
        }
        catch { Dispose(); throw; }
    }

    public Dynarec.TranslationIdentity Identity => FrontendIdentity;
    public int StateBytes => checked((int)Sh4ContextLayout.Size);

    private void EnsureOwner()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _ownerThread)
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
    }

    public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
    {
        EnsureOwner();
        if (!ReferenceEquals(memory, _memory) || location != GetKey())
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        Dynarec.IrRegion? region = location.Continuation != 0
            ? TranslateContinuation(location) : _driver.CapturePortableIR(location);
        if (region is null)
        {
            // The architectural cold fetch raises its own instruction/address exception.
            var builder = new Dynarec.RegionBuilder(Identity, location, StateBytes, []);
            uint physical = _driver.Mmu.Enabled ? _driver.PortablePhysicalPC : checked((uint)location.Pc);
            uint canonical = _driver.CanonicalCodeAddress(physical);
            builder.AddDependency(new(Sh4CompilationConstants.CodeSpace, canonical, 1, CodeGeneration(canonical)));
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            builder.Exit(Dynarec.ExitReason.Unsupported, builder.AddExit(location, [], false));
            region = builder.Finish(entry);
        }
        Remember(location, region.Dependencies);
        return region;
    }

    public bool IsCurrent(Dynarec.CodeDependency dependency)
        => dependency.Space == Sh4CompilationConstants.ContinuationCodeSpace
            ? dependency.Length == 1 && dependency.Generation == dependency.Address &&
                _resumeSources.ContainsKey(dependency.Address)
            : dependency.Space == Sh4CompilationConstants.CodeSpace &&
            dependency.Address <= uint.MaxValue && dependency.Length != 0 &&
            dependency.Generation == CodeGeneration((uint)dependency.Address);

    private void Remember(Dynarec.TranslationLocation location, ReadOnlySpan<Dynarec.CodeDependency> dependencies)
    {
        if (_compiled.ContainsKey(location))
        {
            _compiled[location] = dependencies.ToArray();
            return;
        }
        while (_compiled.Count >= Sh4CompilationConstants.MaximumBindings)
        {
            if (!_compileOrder.TryDequeue(out var oldest))
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            if (!_compiled.Remove(oldest, out var previous)) continue;
            _resumeSourcesDirty = true;
            foreach (var dependency in previous)
                _runtime!.Invalidate(dependency.Space, dependency.Address, dependency.Length);
        }
        _compiled.Add(location, dependencies.ToArray());
        _compileOrder.Enqueue(location);
    }

    internal void RunSlice()
    {
        EnsureOwner();
        if (_running) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        if (_context.CycleCounter <= 0) return;
        PublishPendingRamPages();
        _serviceException = null;
        _running = true;
        try
        {
            uint budget = (uint)_context.CycleCounter;
            ulong remaining = budget;
            Dynarec.NativeExecutionResult result;
            do
            {
                result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                    GetKey(), remaining, remaining, GetFloatingEnvironment());
                _floatingEnvironment = result.Floating;
                var failure = _serviceException;
                _serviceException = null;
                if (failure is not null)
                {
                    _continuationKey = null;
                    failure.Throw();
                }
                CommitKey(result.Location);
                remaining = result.Remaining;
                if (_continuationKey is not null && remaining == 0)
                    throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            } while (_continuationKey is not null);
            ReleaseRetiredResumeSources();

            // A whole block must fit its reservation. Complete the remaining slice
            // with the existing cold instruction path when the next block cannot fit.
            if (_context.CpuRunning &&
                (result.Reason == Dynarec.ExitReason.Unsupported ||
                 result.Reason == Dynarec.ExitReason.Budget && _context.CycleCounter > 0))
            {
                _driver.ExecutePortableColdStep();
                RefreshControlKey();
            }
            else if (result.Reason is Dynarec.ExitReason.Fault or Dynarec.ExitReason.Service)
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        }
        finally
        {
            _running = false;
            GC.KeepAlive(this);
        }
    }

    internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);

    internal void Invalidate()
    {
        EnsureOwner();
        _runtime!.Invalidate(Sh4CompilationConstants.CodeSpace, 0, (ulong)uint.MaxValue + 1);
        _compiled.Clear();
        if (_continuationKey is null) _resumeSources.Clear();
        _resumeSourcesDirty = true;
        _compileOrder.Clear();
        ReleaseRamViews(unmap: true);
        ReleaseCodePages(unmap: true);
    }

    public void Dispose()
    {
        if (_disposed) return;
        EnsureOwner();
        if (_running) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        Exception? failure = null;
        try
        {
            Release(_runtime); _runtime = null;
            Release(_memory); _memory = null;
            Release(_services); _services = null;
            Release(_execution); _execution = null;
        }
        finally
        {
            try { ReleaseCodePages(unmap: false); }
            catch (Exception error) { Record(error); }
            finally
            {
                try { ReleaseRamViews(unmap: false); }
                catch (Exception error) { Record(error); }
                finally
                {
                    Release(_serviceOwner); _serviceOwner = null;
                    Release(_state); _state = null;
                    _compiled.Clear(); _compileOrder.Clear(); _codeGenerations.Clear();
                    _resumeSources.Clear(); _continuationKey = null;
                    _retiredResumeSources.Clear(); _resumeSourcesDirty = false;
                    _disposed = true;
                }
            }
        }
        if (failure is not null) throw failure;

        void Record(Exception error)
            => failure = failure is null ? error : new AggregateException(failure, error);
        void Release(IDisposable? item)
        {
            try { item?.Dispose(); }
            catch (Exception error) { Record(error); }
        }
    }

    private sealed class BorrowedState(nint address) : SafeHandle(address, true)
    {
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle() { handle = 0; return true; }
    }

    private sealed class ServiceOwner : SafeHandle
    {
        internal ServiceOwner(Sh4PortableFrontend owner) : base(0, true)
            => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle()
        {
            GCHandle.FromIntPtr(handle).Free();
            handle = 0;
            return true;
        }
    }
}

