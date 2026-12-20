using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed unsafe partial class PortableFrontend : DynarecApi.IFrontend, IDisposable
    {
        private static readonly DynarecApi.HelperSignature[] Signatures =
        [
            new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]), // Read8
            new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]), // Read16
            new(DynarecApi.IrType.I32, [DynarecApi.IrType.I32]), // Read32
            new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]), // Write8
            new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]), // Write16
            new(null, [DynarecApi.IrType.I32, DynarecApi.IrType.I32]), // Write32
            new(null, [DynarecApi.IrType.I32]), // Charge
            new(null, []), // Illegal
            new(null, []), // IllegalSlot
            new(null, []), // Sleep
            new(DynarecApi.IrType.I64, [DynarecApi.IrType.I32]), // DtIdleWindow
            new(null, [DynarecApi.IrType.I32]), // RefreshReadPage
        ];
        private readonly Sh2<TBus> _cpu;
        private readonly PortableStateLayout _layout;
        private readonly DynarecApi.FrontendContract _identity;
        private readonly DynarecApi.CompilationPool.Lease _lease;
        private DynarecApi.ExecutionEngine? _engine;
        private int _ownerThread;
        private bool _running;
        private bool _disposed;
        internal PortableFrontend(Sh2<TBus> cpu)
        {
            _cpu = cpu;
            _layout = PortableStateLayout.For(cpu);
            _identity = new(new Guid(Sh2GenericJitConstants.FrontendId), Sh2GenericJitConstants.FrontendRevision, _layout.Revision, Sh2GenericJitConstants.HelperRevision);
            _ownerThread = Environment.CurrentManagedThreadId;
            _lease = DynarecApi.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new DynarecApi.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new DynarecApi.RuntimePolicy(Sh2GenericJitConstants.HotThreshold, Sh2GenericJitConstants.RetryDispatches, cpu._compiledBlockCacheCapacity,
                        DynarecApi.CompilationPolicy.MaximumCompilers, Sh2GenericJitConstants.DependencyPageShift), Layouts);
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
            if (_running) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
            _engine!.TransferOwnership();
            _ownerThread = thread;
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running || _cpu._portableStatePointer == 0) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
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
        public DynarecApi.FrontendContract Contract => _identity;
        public nint StatePointer => _cpu._portableStatePointer;
        public int StateBytes => _layout.StateBytes;
        public IReadOnlyList<DynarecApi.HelperSignature> Helpers => Signatures;
        public DynarecApi.Key GetKey() => _cpu.GetPortableKey();
        public void SetInstructionPoint(DynarecApi.Key key) { }
        public void CommitKey(DynarecApi.Key key)
        {
            if (key != _cpu.GetPortableKey()) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
        }
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0) throw new InvalidOperationException(Sh2GenericJitConstants.ClockError);
        }
        public bool UsesGuestFloatingEnvironment => false;

        public DynarecApi.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => DynarecApi.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, DynarecApi.FloatingEnvironment environment) { }
        public DynarecApi.StepResult HandleInterrupts() => new(0, DynarecApi.Exit.Dispatch, true);
        public DynarecApi.StepResult HandleFault() => throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
        public DynarecApi.CaptureResult Capture(DynarecApi.Key key)
            => (Sh2GenericJitConstants.Point)(uint)(key.Mode & Sh2GenericJitConstants.PointMask) != Sh2GenericJitConstants.Point.Execute
                ? new(DynarecApi.CaptureStatus.Unsupported, null)
                : new(DynarecApi.CaptureStatus.Ready, new PortableInstructionEmitter(_layout, key).Compile());
        public DynarecApi.StepResult InterpretInstruction()
        {
            if ((Sh2GenericJitConstants.Point)_cpu._portablePoint != Sh2GenericJitConstants.Point.Execute) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
            try { _cpu.ExecuteOpcode((ushort)_cpu._portableOpcode); }
            finally
            {
                _cpu._portablePoint = (uint)Sh2GenericJitConstants.Point.Complete;
                _cpu.GetPortableKey();
            }
            return new(0, DynarecApi.Exit.Stopped, true);
        }
        internal void ExecuteBody(ushort opcode, uint address)
        {
            if (!_running) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
            _cpu._portableOpcode = opcode;
            _cpu._portableFetchAddress = address;
            _cpu._portablePoint = (uint)Sh2GenericJitConstants.Point.Execute;
            _cpu.GetPortableKey();
            try
            {
                DynarecApi.ExecutionResult result = _engine!.Run(Sh2GenericJitConstants.BodyBudget);
                if (!_cpu._portableDisposePending &&
                    (result.Reason != DynarecApi.Exit.Stopped || (Sh2GenericJitConstants.Point)_cpu._portablePoint != Sh2GenericJitConstants.Point.Complete))
                    throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
            }
            finally { _cpu._portablePoint = (uint)Sh2GenericJitConstants.Point.None; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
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
