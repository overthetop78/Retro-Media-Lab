using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly Arm7Di _cpu;
        private ServiceOwner? _serviceOwner;
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
            new Guid(Arm7DiCompilationConstants.FrontendId), Arm7DiCompilationConstants.FrontendRevision,
            Arm7DiCompilationConstants.StateRevision, Arm7DiCompilationConstants.HelperRevision);
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _disposed;
        private bool _invalidatePending;

        internal PortableFrontend(Arm7Di cpu)
        {
            _cpu = cpu;
            try
            {
                _state = new((nint)_cpu.RegisterAddress);
                _serviceOwner = new(this);
                _execution = new();
                // ARM7 bus transactions remain typed hardware services. No host
                // pointer is substituted for a bus access in this translation.
                _memory = new(_execution,
                    [new(Arm7DiCompilationConstants.GuestMemorySpace, Arm7DiCompilationConstants.GuestAddressBits,
                        Arm7DiCompilationConstants.MemoryPageShift)]);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Arm7DiCompilationConstants.GuestAddressBits, 0), Arm7DiCompilationConstants.ArenaBytes, false, false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            _running = true;
        }
        internal void EndBatch() => _running = false;
        internal void Invalidate()
        {
            EnsureOwner();
            if (_running) _invalidatePending = true;
            else _runtime!.Invalidate(Arm7DiCompilationConstants.GuestMemorySpace, 0, Arm7DiCompilationConstants.GuestAddressSpan);
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => Arm7DiCompilationConstants.StateBytes;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location != _cpu.GetPortableKey() || location.MemoryView != 0 || location.Continuation != 0 ||
                (Arm7DiCompilationConstants.Point)(location.Mode & Arm7DiCompilationConstants.PointMask) != Arm7DiCompilationConstants.Point.Execute)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            return new PortableInstructionEmitter(location).Compile();
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Arm7DiCompilationConstants.GuestMemorySpace &&
                dependency.Address == _cpu.PortableWord(Arm7DiCompilationConstants.FetchWord) &&
                dependency.Length == Arm7DiCompilationConstants.InstructionBytes &&
                dependency.Generation == _cpu.PortableWord(Arm7DiCompilationConstants.OpcodeWord);

        internal void ExecuteBody(uint opcode, uint address)
        {
            EnsureOwner();
            if (!_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            _cpu.PortableWord(Arm7DiCompilationConstants.OpcodeWord) = opcode;
            _cpu.PortableWord(Arm7DiCompilationConstants.FetchWord) = address;
            _cpu.PortableWord(Arm7DiCompilationConstants.PointWord) = (uint)Arm7DiCompilationConstants.Point.Execute;
            Dynarec.TranslationLocation location = _cpu.GetPortableKey();
            try
            {
                Dynarec.NativeExecutionResult result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                    location, Arm7DiCompilationConstants.BodyBudget, Arm7DiCompilationConstants.BodyBudget,
                    Dynarec.FloatingEnvironment.Default);
                if (!_cpu._portableTermPending &&
                    (result.Reason != Dynarec.ExitReason.Stop || result.Executed != Arm7DiCompilationConstants.BodyBudget ||
                     result.Remaining != 0 || result.Location != _cpu.GetPortableKey() ||
                     (Arm7DiCompilationConstants.Point)_cpu.PortableWord(Arm7DiCompilationConstants.PointWord) != Arm7DiCompilationConstants.Point.Complete))
                    throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
                if (_invalidatePending)
                {
                    _runtime.Invalidate(Arm7DiCompilationConstants.GuestMemorySpace, 0, Arm7DiCompilationConstants.GuestAddressSpan);
                    _invalidatePending = false;
                }
            }
            finally
            {
                _cpu.PortableWord(Arm7DiCompilationConstants.PointWord) = (uint)Arm7DiCompilationConstants.Point.None;
                GC.KeepAlive(this);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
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
                try { Release(_serviceOwner); _serviceOwner = null; }
                finally { Release(_state); _state = null; _disposed = true; }
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }

        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free();
                handle = 0;
                return true;
            }
        }

        // RegisterStorage is pinned and owned by the containing AICA module.
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true) => SetHandle(address);
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
    }
}
