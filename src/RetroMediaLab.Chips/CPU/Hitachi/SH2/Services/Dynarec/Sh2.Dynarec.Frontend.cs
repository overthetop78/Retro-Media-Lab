using System.Buffers;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed unsafe partial class Sh2PortableFrontend : Dynarec.IRegionFrontend, IDisposable
{
    private readonly Sh2Core _owner;
    private readonly Sh2State _state;
    private readonly Sh2State.NativeScalarLayout _layout;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private BorrowedState? _stateHandle;
    private RegisterMemory? _registerMemory;
    private ServiceOwner? _serviceOwner;
    private Dynarec.ExecutionStorage? _execution;
    private Dynarec.GuestMemory? _memory;
    private Dynarec.ServiceSet? _services;
    private Dynarec.NativeRuntime? _runtime;
    private Sh2Bus? _bus;
    private bool _running;
    private bool _disposed;

    internal Sh2PortableFrontend(Sh2Core owner)
    {
        _owner = owner;
        _state = owner.State;
        _layout = Sh2State.NativeScalarLayout.For(_state);
        try
        {
            _stateHandle = new(_state.JitStatePointer);
            _registerMemory = new(_state.R);
            _serviceOwner = new(this);
            _execution = new();
            _memory = new(_execution,
            [
                new(Sh2CompilationConstants.RegisterSpace, Sh2CompilationConstants.RegisterPageShift, Sh2CompilationConstants.RegisterPageShift),
                new(Sh2CompilationConstants.CodeSpace, Sh2CompilationConstants.DispatchAddressBits, Sh2CompilationConstants.CodePageShift)
            ]);
            _memory.MapRam(Sh2CompilationConstants.RegisterSpace, 0, _registerMemory.Memory);
            _services = CreateServices();
            _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                new(Sh2CompilationConstants.DispatchAddressBits, Sh2CompilationConstants.InstructionAlignmentShift),
                Sh2CompilationConstants.ArenaBytes, false, false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void EnsureIdle()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_running || _ownerThread != Environment.CurrentManagedThreadId)
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
    }
    public Dynarec.TranslationIdentity Identity => Sh2NativeInstructionEmitter.FrontendIdentity;
    public int StateBytes => _layout.StateBytes;
    public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
    {
        if (location != _state.GetJitKey())
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        return new Sh2NativeInstructionEmitter(_layout, location).Compile();
    }
    public bool IsCurrent(Dynarec.CodeDependency dependency)
        => dependency.Space == Sh2CompilationConstants.CodeSpace &&
            dependency.Address == _state.JitFetchAddress &&
            dependency.Length == sizeof(ushort) && dependency.Generation == _state.JitOpcode;

    private void Acquire(uint address, bool isSh1)
    {
        _state.JitFetchAddress = address;
        _state.Instruction = Sh2Interpreter.FetchInstruction(_bus!, address);
        _state.JitOpcode = _state.Instruction;
        _state.JitProfile = isSh1 ? Sh2CompilationConstants.Sh1Profile : 0;
        _state.JitPoint = (uint)Sh2CompilationConstants.Point.Execute;
        _state.GetJitKey();
    }
    private void ExecuteAcquired()
    {
        uint delayDepth = 0;
        while (!_owner.PortableDisposePending)
        {
            Dynarec.NativeExecutionResult result = _runtime!.Run(_stateHandle!, StateBytes,
                _serviceOwner, _state.GetJitKey(), Sh2CompilationConstants.BodyBudget,
                Sh2CompilationConstants.BodyBudget, Dynarec.FloatingEnvironment.Default);
            if (_owner.PortableDisposePending) return;
            if (result.Reason != Dynarec.ExitReason.Stop || result.Executed != Sh2CompilationConstants.BodyBudget ||
                result.Remaining != 0 || result.Location != _state.GetJitKey())
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            if ((Sh2CompilationConstants.Point)_state.JitPoint == Sh2CompilationConstants.Point.DelaySlot)
            {
                delayDepth = unchecked(delayDepth + 1);
                Acquire(_state.JitDelayAddress, _bus!.Sh1 is not null);
                continue;
            }
            if ((Sh2CompilationConstants.Point)_state.JitPoint != Sh2CompilationConstants.Point.Complete)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _state.PC = unchecked(_state.PC - delayDepth * sizeof(ushort));
            return;
        }
    }
    internal void ExecuteBatch(Sh2Bus bus, uint cycles, bool isSh1)
    {
        EnsureIdle();
        _stateHandle!.SetAddress(_state.JitStatePointer);
        _bus = bus;
        _running = true;
        try
        {
            Sh2Interpreter.PrepareNativeExecution(_state, bus, cycles, isSh1);
            while (_state.Cycles < cycles && !_owner.PortableDisposePending && !_state.ExecutionExitRequested)
            {
                uint before = _state.Cycles;
                Acquire(_state.PC, isSh1);
                ExecuteAcquired();
                if (isSh1 && !_owner.PortableDisposePending)
                    bus.Sh1!.ExecuteDma(unchecked((int)(_state.Cycles - before)));
            }
        }
        finally
        {
            _state.JitPoint = (uint)Sh2CompilationConstants.Point.None;
            _bus = null;
            _running = false;
            _stateHandle.SetAddress(0);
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
            try { Release(_registerMemory); _registerMemory = null; }
            finally
            {
                Release(_serviceOwner); _serviceOwner = null;
                Release(_stateHandle); _stateHandle = null;
                _bus = null;
                _disposed = true;
            }
        }
        if (failure is not null) throw failure;
        void Release(IDisposable? item)
        {
            try { item?.Dispose(); }
            catch (Exception error)
            { failure = failure is null ? error : new AggregateException(failure, error); }
        }
    }
    // ExecutePortable pins the scalar object for the whole batch. This handle
    // borrows that address only; it neither pins nor frees the CPU's object.
    private sealed class BorrowedState : SafeHandle
    {
        internal BorrowedState(nint address) : base(0, true)
        {
            if (address == 0) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            SetHandle(address);
        }
        internal void SetAddress(nint address) => SetHandle(address);
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle() { handle = 0; return true; }
    }
    private sealed class ServiceOwner : SafeHandle
    {
        internal ServiceOwner(Sh2PortableFrontend owner) : base(0, true)
            => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle()
        { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
    }
    private sealed class RegisterMemory : MemoryManager<byte>
    {
        private GCHandle _pin;
        private nint _address;
        internal RegisterMemory(uint[] registers)
        {
            if (registers.Length != Sh2CompilationConstants.RegisterCount)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _pin = GCHandle.Alloc(registers, GCHandleType.Pinned);
            _address = _pin.AddrOfPinnedObject();
        }
        public override Span<byte> GetSpan()
        {
            ObjectDisposedException.ThrowIf(_address == 0, this);
            return new((void*)_address, Sh2CompilationConstants.RegisterBytes);
        }
        public override MemoryHandle Pin(int elementIndex = 0)
        {
            ObjectDisposedException.ThrowIf(_address == 0, this);
            if ((uint)elementIndex > Sh2CompilationConstants.RegisterBytes)
                throw new ArgumentOutOfRangeException(nameof(elementIndex));
            return new((byte*)_address + elementIndex);
        }
        public override void Unpin() { }
        protected override void Dispose(bool disposing)
        {
            if (_address == 0) return;
            _address = 0;
            _pin.Free();
        }
    }
}
