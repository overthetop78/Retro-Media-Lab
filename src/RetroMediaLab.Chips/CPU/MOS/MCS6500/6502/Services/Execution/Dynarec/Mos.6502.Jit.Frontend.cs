using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private bool _portableInterpreting;

    private sealed unsafe partial class PortableFrontend : Dynarec.IFrontend, IDisposable
    {
        private static readonly Dynarec.FrontendContract FrontendIdentity = new(
            new Guid(Cpu6502JitConstants.FrontendId), Cpu6502JitConstants.FrontendRevision, Cpu6502JitConstants.StateRevision, Cpu6502JitConstants.HelperRevision);
        private static readonly Dynarec.HelperSignature[] HelperSignatures =
        [
            new(Dynarec.IrType.I32, []), // BeforePhase
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32, Dynarec.IrType.I32]), // Read
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32, Dynarec.IrType.I32]), // Write
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32, Dynarec.IrType.I32, Dynarec.IrType.I32,
                Dynarec.IrType.I32, Dynarec.IrType.I32]), // FinishPhase
            new(null, []), // ResolveVector
            new(Dynarec.IrType.I32, []), // ReadOpcode
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]), // FinishOpcodeAndEndCycle
            new(null, []), // ResetComplete
            new(null, [Dynarec.IrType.I32]), // MemoryLock
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32]), // EndCycle
            new(null, []), // InvalidateCode
            new(null, [Dynarec.IrType.I32]), // DecodeActualOpcode
            new(Dynarec.IrType.I32, [Dynarec.IrType.I32, Dynarec.IrType.I32], Dynarec.HelperStateEffects.None)
        ];
        private static readonly Dynarec.MemoryLayout[] Layouts =
        [
            new(Cpu6502JitConstants.MetadataSpace, Cpu6502JitConstants.MetadataAddressBits, Cpu6502JitConstants.MetadataAddressBits, Flat: true),
            new(Cpu6502JitConstants.DirectReadSpace, Cpu6502JitConstants.DirectAddressBits, Cpu6502JitConstants.DirectPageShift, Flat: false)
        ];

        private readonly Cpu6502 _cpu;
        private readonly int _ownerThread;
        private readonly uint[] _metadata;
        private readonly Dynarec.CompilationPool.Lease _lease;
        private Dynarec.ExecutionEngine? _engine;
        private Dynarec.MemoryContext? _memory;
        private Func<bool>? _canContinue;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu6502 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            _metadata = cpu.cmos ? PortableDecode.Cmos : PortableDecode.Nmos;
            cpu.ExportPortable6502();
            _lease = Dynarec.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new Dynarec.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true,
                        GuestFloatingEnvironment: false, TrackHelperStateWrites: true),
                    new Dynarec.RuntimePolicy(Cpu6502JitConstants.HotThreshold, Cpu6502JitConstants.RetryDispatches, Cpu6502JitConstants.MaximumBindings,
                        Dynarec.CompilationPolicy.MaximumCompilers, Cpu6502JitConstants.DependencyPageShift), Layouts);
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
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
        }

        public Dynarec.FrontendContract Contract => FrontendIdentity;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu.PortableWords));
        public int StateBytes => Cpu6502JitConstants.StateBytes;
        public IReadOnlyList<Dynarec.HelperSignature> Helpers => HelperSignatures;
        public Dynarec.Key GetKey() => _cpu.ExportPortable6502();
        public void SetInstructionPoint(Dynarec.Key instruction) => _cpu.ImportPortable6502();
        public void PrepareHelper(int helper, Dynarec.Key instruction)
            => _cpu.ImportPortable6502();

        public void PrepareHelper(int helper, Dynarec.Key instruction, bool stateDirty)
        {
            if (stateDirty)
                PrepareHelper(helper, instruction);
        }

        public void CommitKey(Dynarec.Key key)
        {
            _cpu.ImportPortable6502();
            Dynarec.Key actual = _cpu.ExportPortable6502();
            if (key != actual)
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
        }

        public ulong CyclesUntilEvent => _cpu._portableSinglePhase
            ? 1UL : _canContinue?.Invoke() == true ? ulong.MaxValue : 0UL;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0)
                throw new InvalidOperationException(Cpu6502JitConstants.ClockError);
        }

        public bool UsesGuestFloatingEnvironment => false;

        public Dynarec.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
            => Dynarec.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, Dynarec.FloatingEnvironment environment) { }

        public void AttachMemory(Dynarec.MemoryContext context)
        {
            if (_memory is not null)
                throw new InvalidOperationException(Cpu6502JitConstants.MemoryError);
            nint pointer = (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_metadata));
            context.Map(Cpu6502JitConstants.MetadataSpace, 0, new Dynarec.FastPage
            {
                Host = pointer,
                Flags = Dynarec.PageFlags.Read,
                ValidBytes = checked((uint)(_metadata.Length * Cpu6502JitConstants.MetadataWordBytes)),
                PhysicalSpace = Cpu6502JitConstants.MetadataSpace,
                PhysicalAddress = 0
            });
            AttachDirectReads(context);
            _memory = context;
        }

        public void DetachMemory(Dynarec.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context))
            {
                try { ReleaseDirectReads(); }
                finally { _memory = null; }
            }
        }

        public Dynarec.CallbackEffect ReadMemorySlow(Dynarec.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space == Cpu6502JitConstants.DirectReadSpace)
            {
                _directReadUnavailable = true;
                _preciseReadAddresses.Add(_cpu._pc);
                _engine!.RetireCurrentNativeBinding();
                return new(Dynarec.CallbackResult.Fault);
            }
            if (access.Space != Cpu6502JitConstants.MetadataSpace || access.Bytes != Cpu6502JitConstants.MetadataWordBytes
                || bytes.Length != Cpu6502JitConstants.MetadataWordBytes
                || (address & (Cpu6502JitConstants.MetadataWordBytes - 1UL)) != 0
                || address / Cpu6502JitConstants.MetadataWordBytes >= (ulong)_metadata.Length)
                throw new InvalidOperationException(Cpu6502JitConstants.MemoryError);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes,
                _metadata[checked((int)(address / Cpu6502JitConstants.MetadataWordBytes))]);
            return new(Dynarec.CallbackResult.Completed);
        }

        public Dynarec.CallbackEffect WriteMemorySlow(Dynarec.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(Cpu6502JitConstants.MemoryError);
        public Dynarec.StepResult HandleFault()
        {
            if (!_directReadUnavailable) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
            _directReadUnavailable = false;
            return InterpretInstruction();
        }
        public Dynarec.StepResult HandleInterrupts()
        {
            long before = _cpu.Cycles;
            PreparePhase();
            return new(checked((uint)(_cpu.Cycles - before)), Dynarec.Exit.Dispatch, true);
        }

        public Dynarec.CaptureResult Capture(Dynarec.Key key)
        {
            EnsureOwner();
            return new(Dynarec.CaptureStatus.Ready, CaptureInstructions(key));
        }

        public Dynarec.StepResult InterpretInstruction()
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
                _cpu._portableSinglePhase ? Dynarec.Exit.Stopped : Dynarec.Exit.Dispatch, true);
        }

        internal void RunOnePhase()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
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
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
            _cpu.RequireCycleBoundary();
            _running = true;
            _canContinue = canContinue;
            _cpu._portableAtomicInstructions = atomicInstructions;
            try
            {
                while (canContinue())
                {
                    Dynarec.ExecutionResult result = _engine!.Run(long.MaxValue);
                    if (result.Reason is Dynarec.Exit.Halt or Dynarec.Exit.Stopped)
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
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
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
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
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
