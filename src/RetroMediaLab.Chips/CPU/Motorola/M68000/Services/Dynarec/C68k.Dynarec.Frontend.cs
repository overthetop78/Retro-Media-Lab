using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000;
internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly C68k _cpu;
        private readonly NativeScalarLayout _layout;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private RegisterMemory? _dataView;
        private RegisterMemory? _addressView;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _executingNative;
        private bool _disposed;

        internal PortableFrontend(C68k cpu)
        {
            _cpu = cpu;
            _layout = NativeScalarLayout.For(cpu);
            try
            {
                _state = new(cpu._jitStatePointer);
                _dataView = new(cpu._data);
                _addressView = new(cpu._address);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution, Layouts);
                _memory.MapRam(C68kConstants.DataRegisterSpace, 0, _dataView.Memory);
                _memory.MapRam(C68kConstants.AddressRegisterSpace, 0, _addressView.Memory);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    Dynarec.DispatchGeometry.Indexed(ushort.MaxValue + 1, C68kConstants.InstructionAlignmentShift),
                    C68kConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner,
                    maximumBindings: C68kConstants.MaximumBindings);
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        public Dynarec.TranslationIdentity Identity => PortableInstructionEmitter.FrontendIdentity;
        public int StateBytes => _layout.StateBytes;
        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(C68kConstants.StateError);
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location != _cpu.GetJitKey()) throw new InvalidOperationException(C68kConstants.StateError);
            return new PortableInstructionEmitter(_layout, location, location.Variant != 0).Compile();
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == C68kConstants.CodeSpace && dependency.Length == sizeof(ushort) &&
                dependency.Address == _cpu.OpcodeAddress &&
                dependency.Generation == _cpu._jitOpcode;
        private void InterpretInstruction()
        {
            if ((C68kConstants.Point)_cpu._jitPoint != C68kConstants.Point.Execute)
                throw new InvalidOperationException(C68kConstants.StateError);
            try
            {
                _cpu._jitExit = (uint)JumpTable.Value[(ushort)_cpu._jitOpcode](
                    _cpu, (ushort)_cpu._jitOpcode, ref _cpu._jitExecutionPc, ref _cpu._jitExecutionCycles);
            }
            finally
            {
                _cpu._jitPoint = (uint)C68kConstants.Point.Complete;
                try { ObserveFetchBuffer(); }
                finally { _cpu.GetJitKey(); }
            }
        }
        internal void ExecuteSlice()
        {
            EnsureIdle();
            if (_cpu._jitStatePointer == 0) throw new InvalidOperationException(C68kConstants.StateError);
            _state!.SetAddress(_cpu._jitStatePointer);
            _running = true;
            try
            {
                RefreshFetchMemory();
                RefreshReadWindow();
                // Each completed opcode debits one native unit. Guest cycles, including
                // bus adjustments, remain in ExecutionCycles and determine the exit.
                ulong maximum = (ulong)Math.Max(1, _cpu._jitExecutionCycles);
                Dynarec.NativeExecutionResult result;
                _executingNative = true;
                try
                {
                    result = _runtime!.Run(_state, StateBytes, _serviceOwner, _cpu.GetJitKey(),
                        maximum, maximum, Dynarec.FloatingEnvironment.Default);
                }
                finally
                {
                    _executingNative = false;
                    GC.KeepAlive(this);
                }
                if (_cpu._portableDisposePending) return;
                if (result.Executed + result.Remaining != maximum || result.Location != _cpu.GetJitKey())
                    throw new InvalidOperationException(C68kConstants.StateError);
                if (result.Reason == Dynarec.ExitReason.Unsupported)
                {
                    // This is the existing interpreter for an untranslated opcode,
                    // not a native implementation or a retry of completed bus work.
                    if ((C68kConstants.Point)_cpu._jitPoint != C68kConstants.Point.Execute)
                        throw new InvalidOperationException(C68kConstants.StateError);
                    InterpretInstruction();
                }
                else if (result.Reason != Dynarec.ExitReason.Stop || result.Executed == 0)
                    throw new InvalidOperationException(C68kConstants.StateError);
                if ((C68kConstants.Point)_cpu._jitPoint != C68kConstants.Point.Complete)
                    throw new InvalidOperationException(C68kConstants.StateError);
                RefreshFetchMemory();
            }
            finally
            {
                _running = false;
                _state.SetAddress(0);
                GC.KeepAlive(this);
            }
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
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
                Release(_dataView); _dataView = null;
                Release(_addressView); _addressView = null;
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state); _state = null;
                _fetchBuffer = null;
                _fetchInstalled = false;
                _fetchPages = 0;
                _cpu._jitFetchReady = 0;
                _cpu._jitReadLength = 0;
                _readWindow = null;
                _readPages = 0;
                _disposed = true;
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
        // The execution driver pins the CPU for the whole ExecutePortable call.
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true)
            {
                if (address == 0) throw new InvalidOperationException(C68kConstants.StateError);
                SetHandle(address);
            }
            internal void SetAddress(nint address) => SetHandle(address);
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
