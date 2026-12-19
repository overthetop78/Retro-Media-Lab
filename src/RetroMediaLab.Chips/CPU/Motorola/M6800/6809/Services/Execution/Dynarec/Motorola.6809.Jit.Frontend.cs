using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract FrontendIdentity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, [])
        ];
        private readonly Cpu6809 _cpu;
        private readonly int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu6809 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            cpu.ExportPortable6809();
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

        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
        }

        public J.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.Portable6809Words));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperSignatures;
        public J.Key GetKey() => _cpu.ExportPortable6809();
        public void SetInstructionPoint(J.Key instruction) => _cpu.ImportPortable6809();
        public void CommitKey(J.Key key)
        {
            _cpu.ImportPortable6809();
            if (key != _cpu.ExportPortable6809())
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
            long before = _cpu.Cycles;
            try
            {
                switch (_cpu._portable6809Stage)
                {
                    case N.Stage.Boundary:
                        _cpu.StepInstruction();
                        break;
                    case N.Stage.FetchOpcode:
                        ContinuePrefixesInterpreted();
                        break;
                    case N.Stage.Execute:
                        FinishInterpreted(_cpu.Execute(_cpu._portable6809Opcode, _cpu._portable6809Page));
                        break;
                    case N.Stage.Indexed:
                    case N.Stage.Stack:
                    case N.Stage.Transfer:
                        _cpu._portable6809ReplayPost = true;
                        FinishInterpreted(_cpu.Execute(_cpu._portable6809Opcode, _cpu._portable6809Page));
                        if (_cpu._portable6809ReplayPost)
                            throw new InvalidOperationException(N.StateError);
                        break;
                    case N.Stage.InterruptReturn:
                        bool entire = _cpu.IsSet(C.EntireState);
                        _cpu.PullRegisters(entire ? N.ReturnEntireMask : N.ReturnPcMask, false);
                        _cpu.Read(_cpu.S);
                        FinishInterpreted((entire ? N.ReturnEntireCycles : N.ReturnFastCycles)
                            + (_cpu._portable6809Page == 0 ? 0 : 1));
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
            }
            finally
            {
                _cpu._portable6809ReplayPost = false;
                _cpu.AbandonPortable6809Continuation();
                _cpu.ExportPortable6809();
            }
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Stopped, true);
        }

        private void ContinuePrefixesInterpreted()
        {
            byte opcode = _cpu.Fetch();
            int page = _cpu._portable6809Page;
            int prefixes = _cpu._portable6809Prefixes;
            while (opcode is C.FirstPrefix or C.SecondPrefix)
            {
                if (page == 0) page = opcode;
                if (++prefixes == C.AddressSpaceSize)
                {
                    _cpu._pendingPage = page;
                    return;
                }
                opcode = _cpu.Fetch();
            }
            _cpu._pendingPage = 0;
            _cpu._portable6809Opcode = opcode;
            _cpu._portable6809Page = page;
            _cpu._portable6809Prefixes = prefixes;
            FinishInterpreted(_cpu.Execute(opcode, page));
        }

        private void FinishInterpreted(int cycles)
        {
            _cpu.RememberStoreFlags(_cpu._portable6809Opcode, _cpu._portable6809Page);
            _cpu.Pad(_cpu._portable6809Start,
                checked(cycles + _cpu._indexedCycles + _cpu._portable6809Prefixes
                    - (_cpu._portable6809Page == 0 ? 0 : 1)));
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
                _cpu._portable6809ReplayPost = false;
                _cpu.AbandonPortable6809Continuation();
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
