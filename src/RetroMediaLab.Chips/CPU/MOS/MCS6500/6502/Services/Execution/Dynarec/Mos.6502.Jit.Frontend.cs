using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private bool _portableInterpreting;

    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract FrontendIdentity = new(
            new Guid(N.FrontendId), N.FrontendRevision, N.StateRevision, N.HelperRevision);
        private static readonly J.HelperSignature[] HelperSignatures =
        [
            new(J.IrType.I32, []), // BeforePhase
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // Read
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // Write
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32, J.IrType.I32,
                J.IrType.I32, J.IrType.I32]), // FinishPhase
            new(null, []), // ResolveVector
            new(J.IrType.I32, []), // ReadOpcode
            new(J.IrType.I32, [J.IrType.I32]), // FinishOpcodeAndEndCycle
            new(null, []), // ResetComplete
            new(null, [J.IrType.I32]), // MemoryLock
            new(J.IrType.I32, [J.IrType.I32]), // EndCycle
            new(null, []), // InvalidateCode
            new(null, [J.IrType.I32]), // DecodeActualOpcode
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32], J.HelperStateEffects.None)
        ];
        private static readonly J.MemoryLayout[] Layouts =
        [
            new(N.MetadataSpace, N.MetadataAddressBits, N.MetadataAddressBits, Flat: true),
            new(N.DirectReadSpace, N.DirectAddressBits, N.DirectPageShift, Flat: false)
        ];

        private readonly Cpu6502 _cpu;
        private readonly int _ownerThread;
        private readonly uint[] _metadata;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private Func<bool>? _canContinue;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu6502 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            _metadata = cpu.cmos ? PortableDecode.Cmos : PortableDecode.Nmos;
            cpu.ExportPortable6502();
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true,
                        GuestFloatingEnvironment: false, TrackHelperStateWrites: true),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, N.DependencyPageShift), Layouts);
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

        public J.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.PortableWords));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperSignatures;
        public J.Key GetKey() => _cpu.ExportPortable6502();
        public void SetInstructionPoint(J.Key instruction) => _cpu.ImportPortable6502();
        public void PrepareHelper(int helper, J.Key instruction)
            => _cpu.ImportPortable6502();

        public void PrepareHelper(int helper, J.Key instruction, bool stateDirty)
        {
            if (stateDirty)
                PrepareHelper(helper, instruction);
        }

        public void CommitKey(J.Key key)
        {
            _cpu.ImportPortable6502();
            J.Key actual = _cpu.ExportPortable6502();
            if (key != actual)
                throw new InvalidOperationException(N.StateError);
        }

        public ulong CyclesUntilEvent => _cpu._portableSinglePhase
            ? 1UL : _canContinue?.Invoke() == true ? ulong.MaxValue : 0UL;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0)
                throw new InvalidOperationException(N.ClockError);
        }

        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
            => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }

        public void AttachMemory(J.MemoryContext context)
        {
            if (_memory is not null)
                throw new InvalidOperationException(N.MemoryError);
            nint pointer = (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_metadata));
            context.Map(N.MetadataSpace, 0, new J.FastPage
            {
                Host = pointer,
                Flags = J.PageFlags.Read,
                ValidBytes = checked((uint)(_metadata.Length * N.MetadataWordBytes)),
                PhysicalSpace = N.MetadataSpace,
                PhysicalAddress = 0
            });
            AttachDirectReads(context);
            _memory = context;
        }

        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context))
            {
                try { ReleaseDirectReads(); }
                finally { _memory = null; }
            }
        }

        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space == N.DirectReadSpace)
            {
                _directReadUnavailable = true;
                _preciseReadAddresses.Add(_cpu._pc);
                _engine!.RetireCurrentNativeBinding();
                return new(J.CallbackResult.Fault);
            }
            if (access.Space != N.MetadataSpace || access.Bytes != N.MetadataWordBytes
                || bytes.Length != N.MetadataWordBytes
                || (address & (N.MetadataWordBytes - 1UL)) != 0
                || address / N.MetadataWordBytes >= (ulong)_metadata.Length)
                throw new InvalidOperationException(N.MemoryError);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes,
                _metadata[checked((int)(address / N.MetadataWordBytes))]);
            return new(J.CallbackResult.Completed);
        }

        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(N.MemoryError);
        public J.StepResult HandleFault()
        {
            if (!_directReadUnavailable) throw new InvalidOperationException(N.StateError);
            _directReadUnavailable = false;
            return InterpretInstruction();
        }
        public J.StepResult HandleInterrupts()
        {
            long before = _cpu.Cycles;
            PreparePhase();
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Dispatch, true);
        }

        public J.CaptureResult Capture(J.Key key)
        {
            EnsureOwner();
            return new(J.CaptureStatus.Ready, CaptureInstructions(key));
        }

        public J.StepResult InterpretInstruction()
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstructionInProgress = false;
#endif
            long before = _cpu.Cycles;
            _cpu._portableInterpreting = true;
            try
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.ClockCmos();
                    else _cpu.ClockNmos();
                }
                else if (_cpu._portableAtomicInstructions)
                {
                    _cpu.Step();
                }
                else
                {
                    _cpu.Clock();
                }
            }
            finally
            {
                _cpu._portableInterpreting = false;
                _cpu.ExportPortable6502();
            }
            return new(checked((uint)(_cpu.Cycles - before)),
                _cpu._portableSinglePhase ? J.Exit.Stopped : J.Exit.Dispatch, true);
        }

        internal void RunOnePhase()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(N.StateError);
            _running = true;
            _cpu._portableSinglePhase = true;
            try { _engine!.Run(1); }
            finally
            {
                _cpu._portableSinglePhase = false;
                _running = false;
            }
        }

        internal void RunWhile(Func<bool> canContinue, bool atomicInstructions = false)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(canContinue);
            if (_running)
                throw new InvalidOperationException(N.StateError);
            _cpu.RequireCycleBoundary();
            _running = true;
            _canContinue = canContinue;
            _cpu._portableAtomicInstructions = atomicInstructions;
            try
            {
                while (canContinue())
                {
                    J.ExecutionResult result = _engine!.Run(long.MaxValue);
                    if (result.Reason is J.Exit.Halt or J.Exit.Stopped)
                        return;
                }
            }
            finally
            {
                try { _cpu.FinishPortableClock(); }
                finally
                {
                    _canContinue = null;
                    _cpu._portableAtomicInstructions = false;
                    _running = false;
                }
            }
        }

        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(N.StateError);
        }

        internal void Invalidate()
        {
            AssertCanDispose();
            _instructionBlockStarts.Clear();
            _preciseReadAddresses.Clear();
            _engine!.InvalidateCode();
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(N.StateError);
            try { _engine?.Dispose(); }
            finally
            {
                try { _cpu.FinishPortableClock(); }
                finally
                {
                    try { _lease.Dispose(); }
                    finally
                    {
                        _engine = null;
                        _memory = null;
                        _canContinue = null;
                        _disposed = true;
                    }
                }
            }
        }
    }
}
