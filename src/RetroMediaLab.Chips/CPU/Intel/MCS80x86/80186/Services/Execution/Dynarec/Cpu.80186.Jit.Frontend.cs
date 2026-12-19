using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract FrontendIdentity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []),
            new(J.IrType.I32, []),
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, []),
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [J.IrType.I32])
        ];
        private readonly Cpu80186 _cpu;
        private readonly int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu80186 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            cpu.ExportPortable80186();
            cpu._portable80186FetchHistory ??= new byte[N.FetchHistoryCapacity];
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: false, DirectLinking: true),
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
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(N.StateError);
        }

        internal bool IsRunning => _running;

        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
        }

        public J.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.Portable80186Words));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperSignatures;
        public J.Key GetKey() => _cpu.ExportPortable80186();
        public void SetInstructionPoint(J.Key instruction) => _cpu.ImportPortable80186();
        public void CommitKey(J.Key key)
        {
            _cpu.ImportPortable80186();
            if (key != _cpu.ExportPortable80186())
                throw new InvalidOperationException(N.StateError);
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
        public void AttachMemory(J.MemoryContext context)
        {
            if (_memory is not null) throw new InvalidOperationException(N.StateError);
            _memory = context;
        }
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(N.StateError);
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(N.StateError);
        public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);

        public J.CaptureResult Capture(J.Key key)
        {
            EnsureOwner();
            return new(J.CaptureStatus.Ready, CompileContinuation(key));
        }

        public J.StepResult InterpretInstruction()
        {
            EnsureOwner();
            long before = _cpu.Cycles;
            try
            {
                _cpu.ContinuePortable80186Interpreted();
            }
            finally
            {
                _cpu._portable80186Replay = false;
                _cpu.ExportPortable80186();
            }
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Stopped, true);
        }

        internal void RunInstruction()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            _running = true;
            try
            {
                J.ExecutionResult result = _engine!.Run(long.MaxValue);
                if (result.Reason is not (J.Exit.Stopped or J.Exit.Halt))
                    throw new InvalidOperationException(N.StateError);
            }
            finally
            {
                _cpu._portable80186Replay = false;
                _cpu.AbandonPortable80186();
                _running = false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            AssertCanDispose();
            try { _engine?.Dispose(); }
            finally
            {
                try { _lease.Dispose(); }
                finally
                {
                    _engine = null;
                    _memory = null;
                    _disposed = true;
                }
            }
        }
    }
}
