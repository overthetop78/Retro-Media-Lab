using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract Identity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] Signatures =
        [
            new(J.IrType.I32, [J.IrType.I32]), // ReadByte
            new(J.IrType.I32, [J.IrType.I32]), // ReadWord
            new(J.IrType.I32, [J.IrType.I32]), // ReadLong
            new(J.IrType.I32, [J.IrType.I32]), // ReadLongDecrement
            new(null, [J.IrType.I32, J.IrType.I32]), // WriteByte
            new(null, [J.IrType.I32, J.IrType.I32]), // WriteWord
            new(null, [J.IrType.I32, J.IrType.I32]), // WriteLong
            new(null, [J.IrType.I32, J.IrType.I32]), // WriteLongDecrement
            new(null, [J.IrType.I32]), // SetExecutionPc
            new(null, []), // ResetSignal
        ];
        private readonly C68k _cpu;
        private readonly NativeScalarLayout _layout;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private int _ownerThread;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(C68k cpu)
        {
            _cpu = cpu;
            _layout = NativeScalarLayout.For(cpu);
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
                    finally
                    {
                        try { ReleaseMemory(); }
                        finally { _lease.Dispose(); }
                    }
                }
            }
        }
        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running) throw new InvalidOperationException(N.StateError);
            int thread = Environment.CurrentManagedThreadId;
            if (_ownerThread == thread) return;
            // Caller owns the CPU lifetime gate for the entire Execute/Dispose.
            _engine!.TransferOwnership();
            _ownerThread = thread;
        }
        public J.FrontendContract Contract => Identity;
        public nint StatePointer => _cpu._jitStatePointer;
        public int StateBytes => _layout.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => _cpu.GetJitKey();
        public void SetInstructionPoint(J.Key key) { }
        public void CommitKey(J.Key key)
        {
            if (key != _cpu.GetJitKey()) throw new InvalidOperationException(N.StateError);
        }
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
        public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);
        public J.CaptureResult Capture(J.Key key)
        {
            if ((N.Point)(uint)(key.Mode & N.PointMask) != N.Point.Execute)
                return new(J.CaptureStatus.Unsupported, null);
            J.IrBlock? block = new PortableInstructionEmitter(_layout, key).Compile();
            return block is null ? new(J.CaptureStatus.Unsupported, null) : new(J.CaptureStatus.Ready, block);
        }
        public J.StepResult InterpretInstruction()
        {
            if ((N.Point)_cpu._jitPoint != N.Point.Execute) throw new InvalidOperationException(N.StateError);
            try
            {
                _cpu._jitExit = (uint)JumpTable.Value[(ushort)_cpu._jitOpcode](
                    _cpu, (ushort)_cpu._jitOpcode, ref _cpu._jitExecutionPc, ref _cpu._jitExecutionCycles);
            }
            finally
            {
                _cpu._jitPoint = (uint)N.Point.Complete;
                try { RefreshFetchMemory(); }
                finally { _cpu.GetJitKey(); }
            }
            return new(0, J.Exit.Stopped, true);
        }
        internal void ExecuteBody()
        {
            EnsureIdle();
            if (_cpu._jitStatePointer == 0) throw new InvalidOperationException(N.StateError);
            _running = true;
            try
            {
                RefreshFetchMemory();
                J.ExecutionResult result = _engine!.Run(N.BodyBudget);
                if (!_cpu._portableDisposePending &&
                    (result.Reason != J.Exit.Stopped || (N.Point)_cpu._jitPoint != N.Point.Complete))
                    throw new InvalidOperationException(N.StateError);
            }
            finally
            {
                try { ReleaseRetiredFetchPins(); }
                finally { _running = false; }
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
                try { ReleaseMemory(); }
                finally
                {
                    try { _lease.Dispose(); }
                    finally { _engine = null; _disposed = true; }
                }
            }
        }
    }
}
