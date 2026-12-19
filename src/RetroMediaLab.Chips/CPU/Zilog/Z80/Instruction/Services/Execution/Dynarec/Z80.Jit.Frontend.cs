using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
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
            new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, [])
        ];
        private readonly CpuZ80<TBus> _cpu;
        private readonly int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(CpuZ80<TBus> cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            cpu.ExportPortable();
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), Layouts);
                _engine.EnableTiming(cpu._portableProfiling);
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
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(N.StateError);
        }

        internal bool IsRunning => _running;
        internal J.ExecutionDiagnostics Diagnostics
        {
            get { EnsureOwner(); return _engine!.GetDiagnostics(); }
        }
        internal void EnableTiming(bool enabled)
        {
            AssertCanDispose();
            _engine!.EnableTiming(enabled);
        }

        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
        }

        public J.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.PortableWords));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperSignatures;
        public J.Key GetKey()
        {
            ReleaseRetiredWindows();
            return _cpu.ExportPortable();
        }
        public void SetInstructionPoint(J.Key instruction) => _cpu.ImportPortable();
        public void CommitKey(J.Key key)
        {
            _cpu.ImportPortable();
            if (key != _cpu.ExportPortable())
                throw new InvalidOperationException(N.StateError);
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
            uint before = _cpu.Cycles;
            bool complete = false;
            try
            {
                uint[] words = _cpu.PortableWords;
                switch ((N.Stage)words[(int)N.Word.Continuation])
                {
                    case N.Stage.Boundary:
                        if (PrepareInstruction() == N.BoundaryConsumed) break;
                        _cpu._state.after_ei = 0;
                        _cpu.R++;
                        _cpu.Execute_op(_cpu.ROP());
                        break;
                    case N.Stage.Execute:
                    {
                        int opcode = (byte)words[(int)N.Word.Opcode];
                        switch ((N.Page)words[(int)N.Word.OpcodePage])
                        {
                            case N.Page.Base: _cpu.Execute_op(opcode); break;
                            case N.Page.Cb: _cpu.Execute_cb(opcode); break;
                            case N.Page.Ed: _cpu.Execute_ed(opcode); break;
                            case N.Page.Ix: _cpu.Execute_dd(opcode); break;
                            case N.Page.Iy: _cpu.Execute_fd(opcode); break;
                            case N.Page.IndexedCb: _cpu.Execute_xycb(opcode); break;
                            default: throw new InvalidOperationException(N.StateError);
                        }
                        break;
                    }
                    case N.Stage.IndexedBits:
                        _cpu.Execute_xycb(_cpu.ARG());
                        break;
                    case N.Stage.Conditional:
                    {
                        int opcode = (byte)words[(int)N.Word.Opcode];
                        if (opcode is 0x10 or 0x20 or 0x28 or 0x30 or 0x38)
                            _cpu.JR();
                        else if ((opcode & 0xc7) == 0xc4)
                        {
                            _cpu.PUSH(ref _cpu._state.pc);
                            _cpu.PCD = _cpu.EA;
                        }
                        else if ((opcode & 0xc7) == 0xc0)
                        {
                            _cpu.POP(ref _cpu._state.pc);
                            _cpu.WZ = _cpu.PC;
                        }
                        else throw new InvalidOperationException(N.StateError);
                        _cpu.USE_CYCLES(_cpu.cc_ex[opcode]);
                        break;
                    }
                    default: throw new InvalidOperationException(N.StateError);
                }
                complete = true;
            }
            finally
            {
                _cpu.AbandonPortable();
                _cpu.ExportPortable();
                if (complete) RefreshWindows();
            }
            return new(unchecked(_cpu.Cycles - before), J.Exit.Stopped, true);
        }

        internal void Run(uint target)
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(N.StateError);
            _running = true;
            _cpu._portableTarget = target;
            try
            {
                ReleaseRetiredWindows();
                RefreshWindows();
                while (_cpu.Cycles < target)
                {
                    J.ExecutionResult result = _engine!.Run(long.MaxValue);
                    if (result.Reason is not (J.Exit.Stopped or J.Exit.Halt))
                        throw new InvalidOperationException(N.StateError);
                    if (_cpu._portableDisposePending) break;
                }
            }
            finally
            {
                _cpu.AbandonPortable();
                try { ReleaseRetiredWindows(); }
                finally
                {
                    _running = false;
                    if (_cpu._portableDisposePending) _cpu.CompletePortableDisposal();
                }
            }
        }

        internal void RequestDisposal()
        {
            EnsureOwner();
            _cpu._portableDisposePending = true;
            _engine!.RequestStop();
        }

        public void Dispose()
        {
            if (_disposed) return;
            AssertCanDispose();
            try
            {
                try
                {
                    if (_engine is not null)
                        _cpu._portableFinalDiagnostics = _engine.GetDiagnostics();
                }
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
                    _memory = null;
                    _disposed = true;
                }
            }
        }
    }
}
