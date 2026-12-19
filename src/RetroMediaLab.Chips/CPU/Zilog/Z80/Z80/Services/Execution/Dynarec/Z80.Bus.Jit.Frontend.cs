using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed unsafe partial class BusPortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract Identity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] Signatures =
        [
            new(null, []),
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [J.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32])
        ];
        private readonly CpuZ80 _cpu;
        private readonly int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private bool _running, _disposed;

        internal BusPortableFrontend(CpuZ80 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            cpu.ExportBusJit();
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: false, DirectLinking: false),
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

        internal bool IsRunning => _running;
        internal void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(N.StateError);
        }
        public J.FrontendContract Contract => Identity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.BusJitWords));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => _cpu.ExportBusJit();
        public void SetInstructionPoint(J.Key instruction) => _cpu.ImportBusJit();
        public void CommitKey(J.Key key)
        {
            _cpu.ImportBusJit();
            if (key != _cpu.ExportBusJit()) throw new InvalidOperationException(N.StateError);
        }
        public J.CaptureResult Capture(J.Key key)
        {
            EnsureOwner();
            return new(J.CaptureStatus.Ready, new BusInstructionEmitter(key).Compile());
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
        public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);
        public void AttachMemory(J.MemoryContext context) { }
        public void DetachMemory(J.MemoryContext context) { }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(N.StateError);
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(N.StateError);

        public J.StepResult InterpretInstruction()
        {
            EnsureOwner();
            try
            {
                switch (_cpu._busJitPoint)
                {
                    case N.Point.BusCompleted: _cpu.BusCycleCompletedInterpreted(); break;
                    case N.Point.InternalCompleted: _cpu.CompleteInternalInterpreted(); break;
                    case N.Point.DecodeBase: _cpu.Decode(_cpu._opcode); break;
                    case N.Point.DecodeEd: _cpu.DecodeEd(_cpu._opcode); break;
                    case N.Point.DecodeCb: _cpu.DecodeCb(_cpu._opcode); break;
                    case N.Point.DecodeIndexedCb: _cpu.DecodeIndexedCb(_cpu._opcode); break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                return new(0, J.Exit.Stopped, true);
            }
            finally
            {
                _cpu._busJitPoint = N.Point.Complete;
                _cpu.ExportBusJit();
            }
        }

        internal void Execute(N.Point point)
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            _running = true;
            _cpu._busJitPoint = point;
            try
            {
                _cpu.ExportBusJit();
                J.ExecutionResult result = _engine!.Run(1);
                if (result.Reason is not (J.Exit.Stopped or J.Exit.Halt))
                    throw new InvalidOperationException(N.StateError);
            }
            finally
            {
                _cpu._busJitPoint = N.Point.None;
                _running = false;
                _cpu.TryCompleteBusJitDisposal();
            }
        }

        internal void Invalidate()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            _engine!.InvalidateCode();
        }
        internal void RequestStop()
        {
            EnsureOwner();
            _engine!.RequestStop();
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
