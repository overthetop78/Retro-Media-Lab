using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract FrontendContract = new(
            new Guid(N.FrontendId), N.FrontendRevision,
            N.StateLayoutRevision, N.HelperLayoutRevision);
        private static readonly J.HelperSignature[] HelperContracts =
        [
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(J.IrType.I64, [J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(J.IrType.I64, [J.IrType.I32, J.IrType.I32, J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, []),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32])
        ];

        private readonly CpuArm26 _cpu;
        private readonly int _ownerThread;
        private readonly J.CompilationPool.Lease _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private Func<bool>? _canContinue;
        private bool _disposed;

        internal PortableFrontend(CpuArm26 cpu)
        {
            _cpu = cpu;
            _ownerThread = Environment.CurrentManagedThreadId;
            _cpu.ExportPortableControl();
            _lease = J.CompilationPool.Acquire();
            bool adopted = false;
            try
            {
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: false, DirectLinking: true),
                    new J.RuntimePolicy(D.BlockCompileThreshold, D.BlockCompileThreshold,
                        D.BlockCacheEntries, J.CompilationPolicy.MaximumCompilers,
                        N.SoftwareDependencyPageShift), []);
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
                throw new InvalidOperationException(N.StateInvariant);
        }

        public J.FrontendContract Contract => FrontendContract;
        public nint StatePointer => (nint)Unsafe.AsPointer(
            ref MemoryMarshal.GetArrayDataReference(_cpu._registers));
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => HelperContracts;
        public J.Key GetKey() => _cpu.ExportPortableControl();
        public void SetInstructionPoint(J.Key key) => _cpu.SetPortableInstructionPoint(key);
        public void CommitKey(J.Key key) => _cpu.CommitPortableKey(key);
        public ulong CyclesUntilEvent => _canContinue?.Invoke() == true ? ulong.MaxValue : 0;

        public void AdvanceCycles(ulong cycles)
        {
            if (cycles != 0)
                throw new InvalidOperationException(N.UnannouncedCycles);
        }

        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
            => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment)
        {
            // ARM26 ne possède pas d'état flottant invité.
        }

        public void AttachMemory(J.MemoryContext context)
        {
            if (_memory is not null)
                throw new InvalidOperationException(N.StateInvariant);
            _memory = context;
        }

        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context))
                _memory = null;
        }

        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(N.StateInvariant);
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(N.StateInvariant);
        public J.StepResult HandleFault()
        {
            long before = _cpu.Cycles;
            _cpu.ImportPortableStatus();
            uint fault = _cpu._registers[N.FaultWord];
            _cpu._registers[N.FaultWord] = 0;
            switch (fault)
            {
                case N.AddressFault: _cpu.AddressException(); break;
                case N.DataFault: _cpu.DataAbort(); break;
                case N.UndefinedFault: _cpu.UndefinedInstruction(); break;
                default: throw new InvalidOperationException(N.StateInvariant);
            }
            _cpu.ExportPortableControl();
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Dispatch, true);
        }

        public J.StepResult HandleInterrupts()
        {
            long before = _cpu.Cycles;
            _cpu.ImportPortableStatus();
            _cpu.ServicePortableInterrupt();
            _cpu.ExportPortableControl();
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Dispatch, true);
        }

        internal void RunWhile(Func<bool> canContinue)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(canContinue);
            if (_canContinue is not null)
                throw new InvalidOperationException(N.StateInvariant);
            _canContinue = canContinue;
            try
            {
                while (canContinue())
                {
                    J.ExecutionResult result = _engine!.Run(long.MaxValue);
                    if (result.Reason is J.Exit.Stopped or J.Exit.Halt)
                        return;
                }
            }
            finally { _canContinue = null; }
        }

        internal void Invalidate()
        {
            EnsureOwner();
            _engine!.InvalidateCode();
            ClearObservations();
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            try { _engine?.Dispose(); }
            finally
            {
                try { _lease.Dispose(); }
                finally
                {
                    ClearObservations();
                    _engine = null;
                    _memory = null;
                    _canContinue = null;
                    _disposed = true;
                }
            }
        }
    }
}
