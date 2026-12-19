using System.Diagnostics;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract FrontendIdentity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []), // Immediate16
            new(J.IrType.I32, []), // Immediate32
            new(J.IrType.I32, [J.IrType.I32]), // Read8
            new(J.IrType.I32, [J.IrType.I32]), // Read16
            new(J.IrType.I32, [J.IrType.I32]), // Read32
            new(null, [J.IrType.I32, J.IrType.I32]), // Write8
            new(null, [J.IrType.I32, J.IrType.I32]), // Write16
            new(null, [J.IrType.I32, J.IrType.I32]), // Write32
            new(J.IrType.I32, [J.IrType.I32]), // ReadPcRelative8
            new(J.IrType.I32, [J.IrType.I32]), // ReadPcRelative16
            new(J.IrType.I32, [J.IrType.I32]), // ReadPcRelative32
            new(null, [J.IrType.I32]), // ChargeClocks
            new(null, []), // SkipRefresh
            new(null, []), // Finish
            new(null, []), // Synchronize
            new(null, [J.IrType.I32, J.IrType.I32]), // TasWrite
            new(null, [J.IrType.I32]), // SupervisorAndCheck
            new(J.IrType.I32, []), // ReadUserStack
            new(null, [J.IrType.I32]), // WriteUserStack
            new(null, []), // ResetTiming
            new(null, []), // FinishStop
            new(null, []), // FinishRte
            new(null, [J.IrType.I32, J.IrType.I32]), // Exception
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // ConditionalTrap
            new(J.IrType.I32, [J.IrType.I32]), // ConditionalImmediate16
            new(null, [J.IrType.I32]), // MuluTiming
            new(null, [J.IrType.I32]), // MulsTiming
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // DivuTiming
            new(null, [J.IrType.I32, J.IrType.I32]), // DivsTiming
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // ConditionalWrite8
        ];
        private readonly Cpu68000<TBus> _cpu;
        private int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private bool _running;
        private bool _disposed;
        private bool _profiling;
        private readonly HashSet<J.Key> _delayedKeys = [];
        internal long ColdExecutions { get; private set; }
        internal long ColdTicks { get; private set; }
        internal long DelayedColdExecutions { get; private set; }
        internal long DelayedEntries { get; private set; }
        internal long DelayedInstallations { get; private set; }

        internal PortableFrontend(Cpu68000<TBus> cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            _profiling = cpu._portableProfiling;
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true,
                        ForwardGuestState: cpu._useNativeGuestRegisters),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), Layouts);
                _engine.EnableTiming(_profiling);
                adopted = true;
            }
            finally
            {
                if (!adopted)
                {
                    try { _engine?.Dispose(); }
                    finally
                    {
                        try { ReleaseWindows(); }
                        finally { _lease.Dispose(); }
                    }
                }
            }
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            int thread = Environment.CurrentManagedThreadId;
            if (_ownerThread == thread) return;
            if (_running) throw new InvalidOperationException(N.StateError);
            _engine!.TransferOwnership();
            _ownerThread = thread;
        }
        internal bool IsRunning => _running;
        internal int DelayedCachedCount
        {
            get
            {
                EnsureOwner();
                int count = 0;
                foreach (J.Key key in _delayedKeys) if (_engine!.HasBinding(key)) count++;
                return count;
            }
        }
        internal J.ExecutionDiagnostics Diagnostics
        {
            get { ObjectDisposedException.ThrowIf(_disposed, this); return _engine!.GetSnapshotDiagnostics(); }
        }
        internal void EnableTiming(bool enabled)
        {
            EnsureIdle();
            _profiling = enabled;
            ColdTicks = 0;
            _engine!.EnableTiming(enabled);
        }
        internal void EnsureIdle()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
        }
        internal void Invalidate()
        {
            EnsureIdle();
            _engine!.InvalidateCode();
        }
        internal void RequestStop()
        {
            EnsureOwner();
            _engine!.RequestStop();
        }
        public J.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => _cpu.JitStatePointer;
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperSignatures;
        public J.Key GetKey() => _cpu.GetJitKey();
        public void SetInstructionPoint(J.Key key)
        {
            // Live state is the actual CPU backing store, never a copied mirror.
            // In particular, do not rewind PC to the callback's checkpoint.
        }
        public void CommitKey(J.Key key)
        {
            if (key != _cpu.GetJitKey()) throw new InvalidOperationException(N.StateError);
        }
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0) throw new InvalidOperationException(N.ClockError);
        }
        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
            => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);

        public J.CaptureResult Capture(J.Key key)
        {
            EnsureOwner();
            if ((N.Point)(uint)(key.Mode & byte.MaxValue) != N.Point.Execute)
                return new(J.CaptureStatus.Unsupported, null);
            return new(J.CaptureStatus.Ready, new PortableInstructionEmitter(_cpu, key).Compile());
        }

        public J.StepResult InterpretInstruction()
        {
            EnsureOwner();
            if ((N.Point)_cpu.JitScratch(N.Temporary.Point) != N.Point.Execute)
                throw new InvalidOperationException(N.StateError);
            ColdExecutions++;
            _cpu.RecordPortableCold((ushort)_cpu.REG_IR);
            if (_cpu._irqLatency) DelayedColdExecutions++;
            long started = _profiling ? Stopwatch.GetTimestamp() : 0;
            try { _cpu.ExecuteInstructionInterpreted(); }
            finally
            {
                if (_profiling) ColdTicks += Stopwatch.GetTimestamp() - started;
                _cpu.JitScratch(N.Temporary.Point) = (uint)N.Point.Complete;
                try { RefreshWindows(); }
                finally { _cpu.GetJitKey(); }
            }
            return new(0, J.Exit.Stopped, true);
        }

        internal void ExecuteBody()
        {
            EnsureIdle();
            _running = true;
            bool delayed = _cpu._irqLatency;
            bool observe = delayed || _profiling;
            J.Key key = _cpu.GetJitKey();
            bool boundBefore = delayed && _engine!.HasBinding(key);
            J.ExecutionDiagnostics before = observe ? _engine!.GetDiagnostics() : default;
            bool completed = false;
            try
            {
                ReleaseRetiredWindows();
                RefreshWindows();
                J.ExecutionResult result = _engine!.Run(N.BodyBudget);
                if (!_cpu._portableDisposePending &&
                    (result.Reason != J.Exit.Stopped ||
                     (N.Point)_cpu.JitScratch(N.Temporary.Point) != N.Point.Complete))
                    throw new InvalidOperationException(N.StateError);
                completed = result.Reason == J.Exit.Stopped;
            }
            finally
            {
                try
                {
                    if (observe)
                    {
                        J.ExecutionDiagnostics after = _engine!.GetDiagnostics();
                        if (_profiling && completed && after.Entries != before.Entries)
                            _cpu._portableBoundaryExits++;
                        if (delayed)
                        {
                            DelayedEntries += after.Entries - before.Entries;
                            bool boundAfter = _engine.HasBinding(key);
                            if (!boundBefore && boundAfter) DelayedInstallations++;
                            if (boundAfter) _delayedKeys.Add(key);
                        }
                    }
                }
                finally
                {
                    try { ReleaseRetiredWindows(); }
                    finally { _running = false; }
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
            try
            {
                try { _cpu.CapturePortableDiagnostics(this); }
                finally { _engine?.Dispose(); }
            }
            finally
            {
                try
                {
                    try { ReleaseWindows(); }
                    finally { _lease.Dispose(); }
                }
                finally
                {
                    _engine = null;
                    _delayedKeys.Clear();
                    _disposed = true;
                }
            }
        }
    }
}
