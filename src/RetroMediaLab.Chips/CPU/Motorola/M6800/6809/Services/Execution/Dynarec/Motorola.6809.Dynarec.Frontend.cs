using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;
public sealed partial class Cpu6809
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
            new Guid(Cpu6809NativeConstants.FrontendId), Cpu6809NativeConstants.FrontendRevision,
            Cpu6809NativeConstants.StateRevision, Cpu6809NativeConstants.HelperRevision);
        private readonly Cpu6809 _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private readonly Dictionary<ulong, HashSet<Dynarec.TranslationLocation>> _cached = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private int _cachedCount;
        private Func<bool>? _canContinue;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu6809 cpu)
        {
            _cpu = cpu;
            cpu.ExportPortable6809();
            try
            {
                _state = new((nint)System.Runtime.CompilerServices.Unsafe.AsPointer(
                    ref MemoryMarshal.GetArrayDataReference(cpu.Portable6809Words)));
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                [
                    new(Cpu6809NativeConstants.DataSpace, Cpu6809NativeConstants.AddressBits, Cpu6809NativeConstants.PageShift),
                    new(Cpu6809NativeConstants.CodeSpace, Cpu6809NativeConstants.AddressBits, Cpu6809NativeConstants.PageShift)
                ]);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Cpu6809NativeConstants.AddressBits, 0), Cpu6809NativeConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => Cpu6809NativeConstants.StateBytes;
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
        }
        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            _cpu.ImportPortable6809();
            if (location != _cpu.ExportPortable6809())
                throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
            Dynarec.IrRegion region = CompileContinuation(location);
            Track(location);
            return region;
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Cpu6809NativeConstants.CodeSpace && dependency.Length == 1
                && dependency.Address == (dependency.Generation & Cpu6809NativeConstants.WordMask)
                && dependency.Generation == _cpu.Portable6809Mode;
        private void Track(Dynarec.TranslationLocation location)
        {
            if (_cached.TryGetValue(location.Pc, out var current) && current.Contains(location)) return;
            while (_cachedCount >= Cpu6809NativeConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
                if (!_cached.TryGetValue(oldest.Pc, out var previous) || !previous.Contains(oldest)) continue;
                _runtime!.Invalidate(Cpu6809NativeConstants.CodeSpace, oldest.Pc, 1);
                _cachedCount -= previous.Count;
                _cached.Remove(oldest.Pc);
            }
            if (!_cached.TryGetValue(location.Pc, out current)) _cached.Add(location.Pc, current = []);
            current.Add(location);
            _cacheOrder.Enqueue(location);
            _cachedCount++;
        }
        internal void RunInstruction(Func<bool>? canContinue = null)
        {
            AssertCanDispose();
            _running = true;
            _canContinue = canContinue;
            try
            {
                Dynarec.NativeExecutionResult result;
                try
                {
                    result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                        _cpu.ExportPortable6809(), (ulong)long.MaxValue, (ulong)long.MaxValue, Dynarec.FloatingEnvironment.Default);
                }
                finally { _cpu.ImportPortable6809(); }
                var resetFault = _resetFault;
                _resetFault = null;
                resetFault?.Throw();
                if (result.Reason != Dynarec.ExitReason.Stop
                    || _cpu._portable6809Stage != Cpu6809NativeConstants.Stage.Boundary
                    || result.Location != new Dynarec.TranslationLocation(
                        (uint)Cpu6809NativeConstants.Stage.Boundary, _cpu.Portable6809Mode, 0, 0))
                    throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
            }
            finally
            {
                _cpu._portable6809ReplayPost = false;
                _cpu.AbandonPortable6809Continuation();
                _canContinue = null;
                _running = false;
                GC.KeepAlive(this);
            }
        }
        public void Dispose()
        {
            if (_disposed) return;
            AssertCanDispose();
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
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state); _state = null;
                _cached.Clear(); _cacheOrder.Clear(); _cachedCount = 0;
                _disposed = true;
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
        private sealed class BorrowedState(nint address) : SafeHandle(address, true)
        {
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend frontend) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(frontend, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
