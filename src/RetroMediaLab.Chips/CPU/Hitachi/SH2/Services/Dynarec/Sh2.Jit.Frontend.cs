using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed unsafe partial class Sh2PortableFrontend : J.IFrontend, IDisposable
{
    private static readonly J.FrontendContract Identity = new(
        new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
    private static readonly J.HelperSignature[] Signatures =
    [
        new(J.IrType.I32, [J.IrType.I32]), new(J.IrType.I32, [J.IrType.I32]),
        new(J.IrType.I32, [J.IrType.I32]),
        new(null, [J.IrType.I32, J.IrType.I32]), new(null, [J.IrType.I32, J.IrType.I32]),
        new(null, [J.IrType.I32, J.IrType.I32]),
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]),
        new(J.IrType.I32, []),
    ];
    private static readonly J.MemoryLayout[] Layouts =
    [new(N.RegisterSpace, N.RegisterPageShift, N.RegisterPageShift, true)];
    private readonly Sh2Core _owner;
    private readonly Sh2State _state;
    private readonly Sh2State.NativeScalarLayout _layout;
    private readonly J.CompilationPool.Lease _lease;
    private J.ExecutionEngine? _engine;
    private J.MemoryContext? _memoryContext;
    private Sh2Bus? _bus;
    private bool _running;
    private bool _disposed;
    private int _ownerThread;

    internal Sh2PortableFrontend(Sh2Core owner)
    {
        _owner = owner;
        _state = owner.State;
        _layout = Sh2State.NativeScalarLayout.For(_state);
        _ownerThread = Environment.CurrentManagedThreadId;
        _lease = J.CompilationPool.Acquire();
        bool adopted = false;
        try
        {
            _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                    J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), Layouts);
            adopted = true;
        }
        finally
        {
            if (!adopted)
            {
                try { _engine?.Dispose(); }
                finally { _lease.Dispose(); }
            }
        }
    }
    private void EnsureIdle()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_running) throw new InvalidOperationException(N.StateError);
        int thread = Environment.CurrentManagedThreadId;
        if (thread == _ownerThread) return;
        _engine!.TransferOwnership();
        _ownerThread = thread;
    }
    public J.FrontendContract Contract => Identity;
    public nint StatePointer => _state.JitStatePointer;
    public int StateBytes => _layout.StateBytes;
    public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
    public J.Key GetKey() => _state.GetJitKey();
    public void SetInstructionPoint(J.Key key) { }
    public void CommitKey(J.Key key)
    {
        if (key != _state.GetJitKey()) throw new InvalidOperationException(N.StateError);
    }
    public bool UsesEventDeadline => false;
    public ulong CyclesUntilEvent => ulong.MaxValue;
    public void AdvanceCycles(ulong cycles)
    {
        if (cycles != 0) throw new InvalidOperationException(N.ClockError);
    }
    public bool UsesGuestFloatingEnvironment => false;

    public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
    public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
    public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);
    public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);
    public J.CaptureResult Capture(J.Key key)
        => (N.Point)(uint)(key.Mode & N.PointMask) != N.Point.Execute
            ? new(J.CaptureStatus.Unsupported, null)
            : new(J.CaptureStatus.Ready, new Sh2NativeInstructionEmitter(_layout, key).Compile());
    public J.StepResult InterpretInstruction()
    {
        if ((N.Point)_state.JitPoint != N.Point.Execute) throw new InvalidOperationException(N.StateError);
        try { Sh2Interpreter.ExecuteAcquiredCold(_state, _bus!, (_state.JitProfile & N.Sh1Profile) != 0); }
        finally
        {
            _state.JitPoint = (uint)N.Point.Complete;
            _state.GetJitKey();
        }
        return new(0, J.Exit.Stopped, true);
    }
    private void Acquire(uint address, bool isSh1)
    {
        _state.JitFetchAddress = address;
        _state.Instruction = Sh2Interpreter.FetchInstruction(_bus!, address);
        _state.JitOpcode = _state.Instruction;
        _state.JitProfile = isSh1 ? N.Sh1Profile : 0;
        _state.JitPoint = (uint)N.Point.Execute;
        _state.GetJitKey();
    }
    private void ExecuteAcquired()
    {
        uint delayDepth = 0;
        while (!_owner.PortableDisposePending)
        {
            J.ExecutionResult result = _engine!.Run(N.BodyBudget);
            if (_owner.PortableDisposePending) return;
            if (result.Reason != J.Exit.Stopped) throw new InvalidOperationException(N.StateError);
            if ((N.Point)_state.JitPoint == N.Point.DelaySlot)
            {
                delayDepth = unchecked(delayDepth + 1);
                Acquire(_state.JitDelayAddress, _bus!.Sh1 is not null);
                continue;
            }
            if ((N.Point)_state.JitPoint != N.Point.Complete) throw new InvalidOperationException(N.StateError);
            _state.PC = unchecked(_state.PC - delayDepth * sizeof(ushort));
            return;
        }
    }
    internal void ExecuteBatch(Sh2Bus bus, uint cycles, bool isSh1)
    {
        EnsureIdle();
        if (_state.JitStatePointer == 0) throw new InvalidOperationException(N.StateError);
        _bus = bus;
        _running = true;
        try
        {
            Sh2Interpreter.PrepareNativeExecution(_state, bus, cycles, isSh1);
            while (_state.Cycles < cycles && !_owner.PortableDisposePending)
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
            _state.JitPoint = (uint)N.Point.None;
            _bus = null;
            _running = false;
        }
    }
    internal void RequestStop() => _engine?.RequestStop();
    public void Dispose()
    {
        if (_disposed) return;
        EnsureIdle();
        try { _engine?.Dispose(); }
        finally
        {
            try { _lease.Dispose(); }
            finally { _engine = null; _bus = null; _disposed = true; }
        }
    }
}
