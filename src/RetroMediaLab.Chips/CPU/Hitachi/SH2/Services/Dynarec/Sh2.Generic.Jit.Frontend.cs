using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.HelperSignature[] Signatures =
        [
            new(J.IrType.I32, [J.IrType.I32]), // Read8
            new(J.IrType.I32, [J.IrType.I32]), // Read16
            new(J.IrType.I32, [J.IrType.I32]), // Read32
            new(null, [J.IrType.I32, J.IrType.I32]), // Write8
            new(null, [J.IrType.I32, J.IrType.I32]), // Write16
            new(null, [J.IrType.I32, J.IrType.I32]), // Write32
            new(null, [J.IrType.I32]), // Charge
            new(null, []), // Illegal
            new(null, []), // IllegalSlot
            new(null, []), // Sleep
            new(J.IrType.I64, [J.IrType.I32]), // DtIdleWindow
            new(null, [J.IrType.I32]), // RefreshReadPage
        ];
        private readonly Sh2<TBus> _cpu;
        private readonly PortableStateLayout _layout;
        private readonly J.FrontendContract _identity;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private int _ownerThread;
        private bool _running;
        private bool _disposed;
        internal PortableFrontend(Sh2<TBus> cpu)
        {
            _cpu = cpu;
            _layout = PortableStateLayout.For(cpu);
            _identity = new(new Guid(N.FrontendId), N.FrontendRevision, _layout.Revision, N.HelperRevision);
            _ownerThread = Environment.CurrentManagedThreadId;
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, cpu._compiledBlockCacheCapacity,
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
                        try { ReleaseReadViews(unmap: false); }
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
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running || _cpu._portableStatePointer == 0) throw new InvalidOperationException(N.StateError);
            PrepareReadViews();
            _running = true;
        }
        internal void EndBatch() => _running = false;
        internal void Invalidate()
        {
            EnsureOwner();
            // RetireAll keeps the executing binding alive until its frame exits.
            _engine!.InvalidateCode();
        }
        internal void RequestStop() => _engine?.RequestStop();
        public J.FrontendContract Contract => _identity;
        public nint StatePointer => _cpu._portableStatePointer;
        public int StateBytes => _layout.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => _cpu.GetPortableKey();
        public void SetInstructionPoint(J.Key key) { }
        public void CommitKey(J.Key key)
        {
            if (key != _cpu.GetPortableKey()) throw new InvalidOperationException(N.StateError);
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
                : new(J.CaptureStatus.Ready, new PortableInstructionEmitter(_layout, key).Compile());
        public J.StepResult InterpretInstruction()
        {
            if ((N.Point)_cpu._portablePoint != N.Point.Execute) throw new InvalidOperationException(N.StateError);
            try { _cpu.ExecuteOpcode((ushort)_cpu._portableOpcode); }
            finally
            {
                _cpu._portablePoint = (uint)N.Point.Complete;
                _cpu.GetPortableKey();
            }
            return new(0, J.Exit.Stopped, true);
        }
        internal void ExecuteBody(ushort opcode, uint address)
        {
            if (!_running) throw new InvalidOperationException(N.StateError);
            _cpu._portableOpcode = opcode;
            _cpu._portableFetchAddress = address;
            _cpu._portablePoint = (uint)N.Point.Execute;
            _cpu.GetPortableKey();
            try
            {
                J.ExecutionResult result = _engine!.Run(N.BodyBudget);
                if (!_cpu._portableDisposePending &&
                    (result.Reason != J.Exit.Stopped || (N.Point)_cpu._portablePoint != N.Point.Complete))
                    throw new InvalidOperationException(N.StateError);
            }
            finally { _cpu._portablePoint = (uint)N.Point.None; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            try { _engine?.Dispose(); }
            finally
            {
                try { ReleaseReadViews(unmap: false); }
                finally
                {
                    try { _lease.Dispose(); }
                    finally { _engine = null; _disposed = true; }
                }
            }
        }
    }
}
