using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend : Dynarec.IRegionFrontend, IDisposable
{
    private static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
        new Guid(Sh4CompilationConstants.FrontendId), Sh4CompilationConstants.FrontendRevision,
        Sh4CompilationConstants.StateRevision, Sh4CompilationConstants.HelperRevision);
    private readonly Sh4RecompilerDriver _driver;
    private NativeMemoryView? _fscaView;
    private readonly Sh4Context _context;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private BorrowedState? _state;
    private ServiceOwner? _serviceOwner;
    private Dynarec.ExecutionStorage? _execution;
    private NativeMemoryView? _storeQueueView;
    private Dynarec.ServiceSet? _services;
    private Dynarec.NativeRuntime? _runtime;
    private readonly Dictionary<Dynarec.TranslationLocation, Dynarec.CodeDependency[]> _compiled = [];
    private readonly Queue<Dynarec.TranslationLocation> _compileOrder = [];
    private int _capturesSinceMetadataSweep;
    private bool _running;
    private bool _roundingChanged;
    private bool _disposed;

#if RML_DYNAREC_COUNTERS
    private readonly ulong[] _serviceCalls = new ulong[Enum.GetValues<Sh4CompilationConstants.Helper>().Length];
    private readonly ulong[] _resumeCalls = new ulong[Sh4CompilationConstants.ResumeKinds];
    private readonly ulong[] _protectedOpcodes = new ulong[ushort.MaxValue + 1];
    private readonly ulong[] _fallbackOpcodes = new ulong[ushort.MaxValue + 1];
    private ulong _issueOnly, _toPrefix, _fromPrefix, _coldSteps;

    private void ObserveMissing(Dynarec.TranslationLocation from, Dynarec.TranslationLocation to)
    {
        if (to.Continuation != 0)
        {
            _resumeCalls[(to.Continuation - 1) % Sh4CompilationConstants.ResumeKinds]++;
            return;
        }
        if (Sh4CompilationConstants.BudgetAt(to.Pc) != 0) _toPrefix++;
        else if (Sh4CompilationConstants.BudgetAt(from.Pc) != 0) _fromPrefix++;
        else if (from.Continuation == 0 && from.Variant == to.Variant && from.MemoryView == to.MemoryView &&
            from.Mode == to.Mode && Sh4CompilationConstants.IssueAt(from.Pc) != Sh4CompilationConstants.IssueAt(to.Pc))
            _issueOnly++;
    }

    private void AppendCounters(Dictionary<string, ulong> counters)
    {
        counters["Sh4.IssueOnly"] = _issueOnly;
        counters["Sh4.ToPrefix"] = _toPrefix;
        counters["Sh4.FromPrefix"] = _fromPrefix;
        counters["Sh4.ColdSteps"] = _coldSteps;
        foreach (var helper in Enum.GetValues<Sh4CompilationConstants.Helper>())
            counters[$"Sh4.Service.{helper}"] = _serviceCalls[(int)helper];
        for (int kind = 0; kind < _resumeCalls.Length; kind++)
        {
            if (_resumeCalls[kind] == 0) continue;
            string name = kind switch
            {
                Sh4CompilationConstants.ResumeReadWord => "ReadWord",
                Sh4CompilationConstants.ResumeReadWide => "ReadWide",
                Sh4CompilationConstants.ResumeWrite => "Write",
                Sh4CompilationConstants.ResumeProtectedFloating => "ProtectedFloating",
                _ => ((Sh4CompilationConstants.Helper)kind).ToString()
            };
            counters[$"Sh4.Resume.{name}"] = _resumeCalls[kind];
        }
        for (int op = 0; op < _fallbackOpcodes.Length; op++)
        {
            if (_fallbackOpcodes[op] != 0) counters[$"Sh4.Fallback.{op:X4}"] = _fallbackOpcodes[op];
            if (_protectedOpcodes[op] != 0) counters[$"Sh4.Protected.{op:X4}"] = _protectedOpcodes[op];
        }
    }
#endif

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
                new(Sh4CompilationConstants.RamReadSpace, 32, RamReadPageShift),
                new(Sh4CompilationConstants.StoreQueueSpace, 32, Sh4CompilationConstants.StoreQueuePageShift),
                new(Sh4CompilationConstants.CodeSpace, 32, Sh4CompilationConstants.DependencyPageShift),
                new(Sh4CompilationConstants.ContinuationCodeSpace, 64, Sh4CompilationConstants.DependencyPageShift),
                new(Sh4CompilationConstants.FscaSpace,
                    Sh4CompilationConstants.FscaAddressBits,
                    Sh4CompilationConstants.FscaAddressBits)
            ]));
            _storeQueueView = new((nint)(_context.NativeAddress + Sh4ContextLayout.StoreQueueBuffer),
                Sh4ContextLayout.StoreQueueSize * 2);
            _memory!.MapRam(Sh4CompilationConstants.StoreQueueSpace,
                Sh4CompilationConstants.StoreQueueBase, _storeQueueView.Memory);
            _fscaView = new NativeMemoryView(
                (nint)Sh4FscaTable.NativeAddress,
                Sh4CompilationConstants.FscaTableBytes);
            _memory!.MapRom(Sh4CompilationConstants.FscaSpace, 0, _fscaView.Memory);
            _services = CreateServices();
            _runtime = new(_execution, _memory!, _services, this, Dynarec.CreateBackend(),
                new(Sh4CompilationConstants.DispatchBits, 1), Sh4CompilationConstants.ArenaBytes, true, true,
                boundState: _state, boundServiceOwner: _serviceOwner);
#if RML_DYNAREC_COUNTERS
            _runtime.ObserveMissing = ObserveMissing;
            _runtime.AppendCounters = AppendCounters;
#endif
            RefreshControlKey();
        }
        catch { Dispose(); throw; }
    }

    public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
    public Dynarec.TranslationIdentity Identity => FrontendIdentity;
    public int StateBytes => checked((int)Sh4ContextLayout.Size);

    private void EnsureOwner()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _ownerThread)
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
    }

    private bool MatchesInstructionKey(Dynarec.TranslationLocation location)
    {
        uint remaining = Sh4CompilationConstants.BudgetAt(location.Pc);
        return (remaining == 0 || remaining == (uint)_context.CycleCounter) &&
            new Dynarec.TranslationLocation(location.Pc & Sh4CompilationConstants.FullBlockMask,
                location.Mode, location.Variant, location.MemoryView) == GetInstructionKey();
    }

    public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
    {
        EnsureOwner();
        if (!ReferenceEquals(memory, _memory) ||
            (location.Continuation == 0 && !MatchesInstructionKey(location)))
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        Dynarec.IrRegion? region = location.Continuation != 0
            ? TranslateContinuation(location) : _driver.CapturePortableIR(location);
        if (region is null)
        {
            // The architectural cold fetch raises its own instruction/address exception.
            var builder = new Dynarec.RegionBuilder(Identity, location, StateBytes, []);
            uint physical = _driver.Mmu.Enabled ? _driver.PortablePhysicalPC : Sh4CompilationConstants.GuestPc(location.Pc);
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
        if (!_compiled.ContainsKey(location))
            _compileOrder.Enqueue(location);
        _compiled[location] = dependencies.ToArray();
        if (++_capturesSinceMetadataSweep < Sh4CompilationConstants.MetadataSweepInterval)
            return;

        _capturesSinceMetadataSweep = 0;
        int remaining = _compileOrder.Count;
        while (remaining-- > 0)
        {
            var previous = _compileOrder.Dequeue();
            if (!_compiled.ContainsKey(previous)) continue;
            if (previous == location || _runtime!.HasEntry(previous))
            {
                _compileOrder.Enqueue(previous);
                continue;
            }
            _compiled.Remove(previous);
            _resumeSourcesDirty = true;
        }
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
            Dynarec.NativeExecutionResult result;
            do
            {
                result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                    GetKey(), GetFloatingEnvironment());
                _floatingEnvironment = result.Floating;
                if (_roundingChanged)
                {
                    _context.RestoreHostRoundingMode();
                    _roundingChanged = false;
                }
                var failure = _serviceException;
                _serviceException = null;
                if (failure is not null)
                {
                    _continuationKey = null;
                    failure.Throw();
                }
                CommitKey(result.Location);
            } while (_continuationKey is not null);
#if RML_DYNAREC_COUNTERS
            _context.ObserveBoundary?.Invoke();
#endif
            ReleaseRetiredResumeSources();

            if (_context.CpuRunning && result.Reason == Dynarec.ExitReason.Unsupported)
            {
#if RML_DYNAREC_COUNTERS
                _coldSteps++;
#endif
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
        _capturesSinceMetadataSweep = 0;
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
                    Release(_fscaView);
                    _fscaView = null;
                    Release(_storeQueueView); _storeQueueView = null;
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

