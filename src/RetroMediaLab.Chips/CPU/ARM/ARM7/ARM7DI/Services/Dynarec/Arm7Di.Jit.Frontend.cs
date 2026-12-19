using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.HelperSignature[] Signatures =
        [
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, [J.IrType.I32]),
        ];
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private int _ownerThread = Environment.CurrentManagedThreadId;
        private bool _running;
        private bool _disposed;
        internal PortableFrontend()
        {
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), []);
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
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            int thread = Environment.CurrentManagedThreadId;
            if (thread == _ownerThread) return;
            if (_running) throw new InvalidOperationException(N.StateError);
            _engine!.TransferOwnership();
            _ownerThread = thread;
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            _running = true;
        }
        internal void EndBatch() => _running = false;
        internal void Invalidate() { EnsureOwner(); _engine!.InvalidateCode(); }
        internal void RequestStop() => _engine?.RequestStop();
        public void AttachMemory(J.MemoryContext context) { }
        public void DetachMemory(J.MemoryContext context) { }
        public J.FrontendContract Contract => new(new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        public nint StatePointer => (nint)RegisterAddress;
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => GetPortableKey();
        public void SetInstructionPoint(J.Key key) { }
        public void CommitKey(J.Key key)
        {
            if (key != GetPortableKey()) throw new InvalidOperationException(N.StateError);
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
            => (N.Point)(uint)(key.Mode & N.PointMask) == N.Point.Execute
                ? new(J.CaptureStatus.Ready, new PortableInstructionEmitter(key).Compile())
                : new(J.CaptureStatus.Unsupported, null);
        public J.StepResult InterpretInstruction()
        {
            if ((N.Point)PortableWord(N.PointWord) != N.Point.Execute)
                throw new InvalidOperationException(N.StateError);
            int clocks = 0;
            try
            {
                ExecuteInstruction(PortableWord(N.OpcodeWord), ref clocks, readOpcode: false);
            }
            finally
            {
                Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(Reg[(int)Arm7Register.CYCL_CNT].I - (uint)clocks);
                PortableWord(N.PointWord) = (uint)N.Point.Complete;
                GetPortableKey();
            }
            return new(0, J.Exit.Stopped, true);
        }
        internal void ExecuteBody(uint opcode, uint address)
        {
            if (!_running) throw new InvalidOperationException(N.StateError);
            PortableWord(N.OpcodeWord) = opcode;
            PortableWord(N.FetchWord) = address;
            PortableWord(N.PointWord) = (uint)N.Point.Execute;
            GetPortableKey();
            try
            {
                J.ExecutionResult result = _engine!.Run(N.BodyBudget);
                if (!_portableTermPending &&
                    (result.Reason != J.Exit.Stopped || (N.Point)PortableWord(N.PointWord) != N.Point.Complete))
                    throw new InvalidOperationException(N.StateError);
            }
            finally { PortableWord(N.PointWord) = (uint)N.Point.None; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            try { _engine?.Dispose(); }
            finally
            {
                try { _lease.Dispose(); }
                finally { _engine = null; _disposed = true; }
            }
        }
    }
}
