using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed unsafe partial class Sh2PortableFrontend : DynarecApi.IFrontend, IDisposable
{
    private static readonly DynarecApi.FrontendContract Identity = new(
        new Guid(Sh2JitConstants.FrontendId), Sh2JitConstants.FrontendRevision, Sh2JitConstants.StateRevision, Sh2JitConstants.HelperRevision);
    private static readonly DynarecApi.HelperSignature[] Signatures =
    [
        new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]), new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]),
        new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]),
        new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]), new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]),
        new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]),
        new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]),
        new(DynarecApi.IrType.I32, []),
    ];
    private static readonly DynarecApi.MemoryLayout[] Layouts =
    [new(Sh2JitConstants.RegisterSpace, Sh2JitConstants.RegisterPageShift, Sh2JitConstants.RegisterPageShift, true)];
    private readonly Sh2Core _owner;
    private readonly Sh2State _state;
    private readonly Sh2State.NativeScalarLayout _layout;
    private readonly DynarecApi.CompilationPool.Lease _lease;
    private DynarecApi.ExecutionEngine? _engine;
    private DynarecApi.MemoryContext? _memoryContext;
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
        _lease = DynarecApi.CompilationPool.Acquire();
        bool adopted = false;
        try
        {
            _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                new DynarecApi.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                new DynarecApi.RuntimePolicy(Sh2JitConstants.HotThreshold, Sh2JitConstants.RetryDispatches, Sh2JitConstants.MaximumBindings,
                    DynarecApi.CompilationPolicy.MaximumCompilers, Sh2JitConstants.DependencyPageShift), Layouts);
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
        if (_running) throw new InvalidOperationException(Sh2JitConstants.StateError);
        int thread = Environment.CurrentManagedThreadId;
        if (thread == _ownerThread) return;
        _engine!.TransferOwnership();
        _ownerThread = thread;
    }
    public DynarecApi.FrontendContract Contract => Identity;
    public nint StatePointer => _state.JitStatePointer;
    public int StateBytes => _layout.StateBytes;
    public IReadOnlyList<DynarecApi.HelperSignature> Helpers => Signatures;
    public DynarecApi.Key GetKey() => _state.GetJitKey();
    public void SetInstructionPoint(DynarecApi.Key key) { }
    public void CommitKey(DynarecApi.Key key)
    {
        if (key != _state.GetJitKey()) throw new InvalidOperationException(Sh2JitConstants.StateError);
    }
    public bool UsesEventDeadline => false;
    public ulong CyclesUntilEvent => ulong.MaxValue;
    public void AdvanceCycles(ulong cycles)
    {
        if (cycles != 0) throw new InvalidOperationException(Sh2JitConstants.ClockError);
    }
    public bool UsesGuestFloatingEnvironment => false;

    public DynarecApi.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => DynarecApi.FloatingEnvironment.Default;
    public void SetFloatingEnvironment(Native.Target target, DynarecApi.FloatingEnvironment environment) { }
    public DynarecApi.StepResult HandleInterrupts() => new(0, DynarecApi.Exit.Dispatch, true);
    public DynarecApi.StepResult HandleFault() => throw new InvalidOperationException(Sh2JitConstants.StateError);
    public DynarecApi.CaptureResult Capture(DynarecApi.Key key)
        => (Sh2JitConstants.Point)(uint)(key.Mode & Sh2JitConstants.PointMask) != Sh2JitConstants.Point.Execute
            ? new(DynarecApi.CaptureStatus.Unsupported, null)
            : new(DynarecApi.CaptureStatus.Ready, new Sh2NativeInstructionEmitter(_layout, key).Compile());
    public DynarecApi.StepResult InterpretInstruction()
    {
        if ((Sh2JitConstants.Point)_state.JitPoint != Sh2JitConstants.Point.Execute) throw new InvalidOperationException(Sh2JitConstants.StateError);
        try { Sh2Interpreter.ExecuteAcquiredCold(_state, _bus!, (_state.JitProfile & Sh2JitConstants.Sh1Profile) != 0); }
        finally
        {
            _state.JitPoint = (uint)Sh2JitConstants.Point.Complete;
            _state.GetJitKey();
        }
        return new(0, DynarecApi.Exit.Stopped, true);
    }
    private void Acquire(uint address, bool isSh1)
    {
        _state.JitFetchAddress = address;
        _state.Instruction = Sh2Interpreter.FetchInstruction(_bus!, address);
        _state.JitOpcode = _state.Instruction;
        _state.JitProfile = isSh1 ? Sh2JitConstants.Sh1Profile : 0;
        _state.JitPoint = (uint)Sh2JitConstants.Point.Execute;
        _state.GetJitKey();
    }
    private void ExecuteAcquired()
    {
        uint delayDepth = 0;
        while (!_owner.PortableDisposePending)
        {
            DynarecApi.ExecutionResult result = _engine!.Run(Sh2JitConstants.BodyBudget);
            if (_owner.PortableDisposePending) return;
            if (result.Reason != DynarecApi.Exit.Stopped) throw new InvalidOperationException(Sh2JitConstants.StateError);
            if ((Sh2JitConstants.Point)_state.JitPoint == Sh2JitConstants.Point.DelaySlot)
            {
                delayDepth = unchecked(delayDepth + 1);
                Acquire(_state.JitDelayAddress, _bus!.Sh1 is not null);
                continue;
            }
            if ((Sh2JitConstants.Point)_state.JitPoint != Sh2JitConstants.Point.Complete) throw new InvalidOperationException(Sh2JitConstants.StateError);
            _state.PC = unchecked(_state.PC - delayDepth * sizeof(ushort));
            return;
        }
    }
    internal void ExecuteBatch(Sh2Bus bus, uint cycles, bool isSh1)
    {
        EnsureIdle();
        if (_state.JitStatePointer == 0) throw new InvalidOperationException(Sh2JitConstants.StateError);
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
            _state.JitPoint = (uint)Sh2JitConstants.Point.None;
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
