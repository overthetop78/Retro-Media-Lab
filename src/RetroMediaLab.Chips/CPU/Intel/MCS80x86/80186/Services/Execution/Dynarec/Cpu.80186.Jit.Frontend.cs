using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IFrontend, IDisposable
    {
        private static readonly Dynarec.FrontendContract FrontendIdentity = new(
            new Guid(Cpu80186JitConstants.FrontendId), Cpu80186JitConstants.FrontendRevision, Cpu80186JitConstants.StateRevision, Cpu80186JitConstants.HelperRevision);
        private static readonly Dynarec.HelperSignature[] HelperSignatures =
        [
            new(Dynarec.IrType.I32, []),
            new(Dynarec.IrType.I32, []),
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]),
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32, Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32, Dynarec.IrType.I32]),
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]),
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32, Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32, Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32]),
            new(null, []),
            new(null, [Dynarec.IrType.I32, Dynarec.IrType.I32, Dynarec.IrType.I32, Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32]),
            new(null, [Dynarec.IrType.I32]),
            new(null, []),
            new(null, []),
            new(null, [Dynarec.IrType.I32])
        ];
        private readonly Cpu80186 _cpu;
        private readonly int _ownerThread;
        private readonly Dynarec.CompilationPool.Lease _lease;
        private Dynarec.ExecutionEngine? _engine;
        private Dynarec.MemoryContext? _memory;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu80186 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            cpu.ExportPortable80186();
            cpu._portable80186FetchHistory ??= new byte[Cpu80186JitConstants.FetchHistoryCapacity];
            _lease = Dynarec.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new Dynarec.CodeOptions(Optimize: true, FastMemory: false, DirectLinking: true),
                    new Dynarec.RuntimePolicy(Cpu80186JitConstants.HotThreshold, Cpu80186JitConstants.RetryDispatches, Cpu80186JitConstants.MaximumBindings,
                        Dynarec.CompilationPolicy.MaximumCompilers, Cpu80186JitConstants.DependencyPageShift), []);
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
                throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        }

        internal bool IsRunning => _running;

        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        }

        public Dynarec.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.Portable80186Words));
        public int StateBytes => Cpu80186JitConstants.StateBytes;
        public IReadOnlyList<Dynarec.HelperSignature> Helpers => HelperSignatures;
        public Dynarec.Key GetKey() => _cpu.ExportPortable80186();
        public void SetInstructionPoint(Dynarec.Key instruction) => _cpu.ImportPortable80186();
        public void CommitKey(Dynarec.Key key)
        {
            _cpu.ImportPortable80186();
            if (key != _cpu.ExportPortable80186())
                throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        }
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0) throw new InvalidOperationException(Cpu80186JitConstants.ClockError);
        }
        public bool UsesGuestFloatingEnvironment => false;

        public Dynarec.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
            => Dynarec.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, Dynarec.FloatingEnvironment environment) { }
        public void AttachMemory(Dynarec.MemoryContext context)
        {
            if (_memory is not null) throw new InvalidOperationException(Cpu80186JitConstants.StateError);
            _memory = context;
        }
        public void DetachMemory(Dynarec.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }
        public Dynarec.CallbackEffect ReadMemorySlow(Dynarec.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        public Dynarec.CallbackEffect WriteMemorySlow(Dynarec.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        public Dynarec.StepResult HandleFault() => throw new InvalidOperationException(Cpu80186JitConstants.StateError);
        public Dynarec.StepResult HandleInterrupts() => new(0, Dynarec.Exit.Dispatch, true);

        public Dynarec.CaptureResult Capture(Dynarec.Key key)
        {
            EnsureOwner();
            return new(Dynarec.CaptureStatus.Ready, CompileContinuation(key));
        }

        public Dynarec.StepResult InterpretInstruction()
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
            return new(checked((uint)(_cpu.Cycles - before)), Dynarec.Exit.Stopped, true);
        }

        internal void RunInstruction()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Cpu80186JitConstants.StateError);
            _running = true;
            try
            {
                Dynarec.ExecutionResult result = _engine!.Run(long.MaxValue);
                if (result.Reason is not (Dynarec.Exit.Stopped or Dynarec.Exit.Halt))
                    throw new InvalidOperationException(Cpu80186JitConstants.StateError);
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
