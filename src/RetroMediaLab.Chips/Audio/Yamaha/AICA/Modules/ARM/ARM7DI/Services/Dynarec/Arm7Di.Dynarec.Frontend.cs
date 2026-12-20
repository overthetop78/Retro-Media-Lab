using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend : JitApi.IFrontend, IDisposable
    {
        private static readonly JitApi.HelperSignature[] Signatures =
        [
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32]),
        ];
        private readonly JitApi.CompilationPool.Lease _lease;
        private JitApi.ExecutionEngine? _engine;
        private int _ownerThread = Environment.CurrentManagedThreadId;
        private bool _running;
        private bool _disposed;
        internal PortableFrontend()
        {
            _lease = JitApi.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new JitApi.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new JitApi.RuntimePolicy(Arm7JitConstants.HotThreshold, Arm7JitConstants.RetryDispatches, Arm7JitConstants.MaximumBindings,
                        JitApi.CompilationPolicy.MaximumCompilers, Arm7JitConstants.DependencyPageShift), []);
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
            if (_running) throw new InvalidOperationException(Arm7JitConstants.StateError);
            _engine!.TransferOwnership();
            _ownerThread = thread;
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7JitConstants.StateError);
            _running = true;
        }
        internal void EndBatch() => _running = false;
        internal void Invalidate() { EnsureOwner(); _engine!.InvalidateCode(); }
        internal void RequestStop() => _engine?.RequestStop();
        public void AttachMemory(JitApi.MemoryContext context) { }
        public void DetachMemory(JitApi.MemoryContext context) { }
        public JitApi.FrontendContract Contract => new(new Guid(Arm7JitConstants.FrontendId), Arm7JitConstants.FrontendRevision, Arm7JitConstants.StateRevision, Arm7JitConstants.HelperRevision);
        public nint StatePointer => (nint)RegisterAddress;
        public int StateBytes => Arm7JitConstants.StateBytes;
        public IReadOnlyList<JitApi.HelperSignature> Helpers => Signatures;
        public JitApi.Key GetKey() => GetPortableKey();
        public void SetInstructionPoint(JitApi.Key key) { }
        public void CommitKey(JitApi.Key key)
        {
            if (key != GetPortableKey()) throw new InvalidOperationException(Arm7JitConstants.StateError);
        }
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0) throw new InvalidOperationException(Arm7JitConstants.ClockError);
        }
        public bool UsesGuestFloatingEnvironment => false;

        public JitApi.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => JitApi.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, JitApi.FloatingEnvironment environment) { }
        public JitApi.StepResult HandleInterrupts() => new(0, JitApi.Exit.Dispatch, true);
        public JitApi.StepResult HandleFault() => throw new InvalidOperationException(Arm7JitConstants.StateError);
        public JitApi.CaptureResult Capture(JitApi.Key key)
            => (Arm7JitConstants.Point)(uint)(key.Mode & Arm7JitConstants.PointMask) == Arm7JitConstants.Point.Execute
                ? new(JitApi.CaptureStatus.Ready, new PortableInstructionEmitter(key).Compile())
                : new(JitApi.CaptureStatus.Unsupported, null);
        public JitApi.StepResult InterpretInstruction()
        {
            if ((Arm7JitConstants.Point)PortableWord(Arm7JitConstants.PointWord) != Arm7JitConstants.Point.Execute)
                throw new InvalidOperationException(Arm7JitConstants.StateError);
            int clocks = 0;
            try
            {
                ExecuteInstruction(PortableWord(Arm7JitConstants.OpcodeWord), ref clocks, readOpcode: false);
            }
            finally
            {
                Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(Reg[(int)Arm7Register.CYCL_CNT].I - (uint)clocks);
                PortableWord(Arm7JitConstants.PointWord) = (uint)Arm7JitConstants.Point.Complete;
                GetPortableKey();
            }
            return new(0, JitApi.Exit.Stopped, true);
        }
        internal void ExecuteBody(uint opcode, uint address)
        {
            if (!_running) throw new InvalidOperationException(Arm7JitConstants.StateError);
            PortableWord(Arm7JitConstants.OpcodeWord) = opcode;
            PortableWord(Arm7JitConstants.FetchWord) = address;
            PortableWord(Arm7JitConstants.PointWord) = (uint)Arm7JitConstants.Point.Execute;
            GetPortableKey();
            try
            {
                JitApi.ExecutionResult result = _engine!.Run(Arm7JitConstants.BodyBudget);
                if (!_portableTermPending &&
                    (result.Reason != JitApi.Exit.Stopped || (Arm7JitConstants.Point)PortableWord(Arm7JitConstants.PointWord) != Arm7JitConstants.Point.Complete))
                    throw new InvalidOperationException(Arm7JitConstants.StateError);
            }
            finally { PortableWord(Arm7JitConstants.PointWord) = (uint)Arm7JitConstants.Point.None; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7JitConstants.StateError);
            try { _engine?.Dispose(); }
            finally
            {
                try { _lease.Dispose(); }
                finally { _engine = null; _disposed = true; }
            }
        }
    }
}
