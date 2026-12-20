using System.Buffers.Binary;
using System.Runtime.InteropServices;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601
{
    private sealed unsafe class PortableFrontend : JitApi.IFrontend, IDisposable
    {
        private static readonly JitApi.FrontendContract Identity = new(new Guid(SspConstants.FrontendId), SspConstants.Revision, SspConstants.Revision, SspConstants.Revision);
        private static readonly JitApi.HelperSignature[] Signatures =
        [
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, [JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32, JitApi.IrType.I32]),
            new(null, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, []),
            new(null, [JitApi.IrType.I32]),
            new(JitApi.IrType.I32, [])
        ];
        private static readonly JitApi.MemoryLayout[] Layouts =
        [new(SspConstants.InternalRamSpace, SspConstants.PageShift, SspConstants.PageShift, true)];
        private readonly Ssp1601 _owner;
        private GCHandle _pin;
        private JitApi.CompilationPool.Lease? _lease;
        private JitApi.ExecutionEngine? _engine;
        private JitApi.MemoryContext? _memory;
        private int _thread;
        private bool _running;
        private bool _disposed;
        private bool _programChanged;

        internal PortableFrontend(Ssp1601 owner)
        {
            _owner = owner;
            _thread = Environment.CurrentManagedThreadId;
            bool adopted = false;
            try
            {
                _pin = GCHandle.Alloc(owner._state, GCHandleType.Pinned);
                _lease = JitApi.CompilationPool.Acquire();
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new JitApi.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true, ForwardGuestState: false),
                    new JitApi.RuntimePolicy(SspConstants.HotThreshold, SspConstants.RetryDispatches, SspConstants.MaximumBindings,
                        JitApi.CompilationPolicy.MaximumCompilers, SspConstants.CodePageShift), Layouts);
                adopted = true;
            }
            finally
            {
                if (!adopted) Dispose();
            }
        }

        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running) throw new InvalidOperationException(SspConstants.StateError);
            int thread = Environment.CurrentManagedThreadId;
            if (thread == _thread) return;
            _engine!.TransferOwnership();
            _thread = thread;
        }

        public JitApi.FrontendContract Contract => Identity;
        public nint StatePointer => _pin.AddrOfPinnedObject();
        public int StateBytes => SspConstants.StateBytes;
        public IReadOnlyList<JitApi.HelperSignature> Helpers => Signatures;
        public JitApi.Key GetKey() => new(unchecked((ushort)_owner.PortablePc), 0, 0);
        public void SetInstructionPoint(JitApi.Key key) => _owner._pc = _owner.PortablePc;
        public void CommitKey(JitApi.Key key)
        {
            if (key.Mode != 0 || key.Variant != 0 || key.Pc > SspConstants.WordMask)
                throw new InvalidOperationException(SspConstants.StateError);
            if (unchecked((ushort)_owner.PortablePc) != key.Pc)
                throw new InvalidOperationException(SspConstants.StateError);
            _owner._pc = _owner.PortablePc;
        }
        public ulong CyclesUntilEvent => (ulong)Math.Max(0, _owner._cycles);
        public void AdvanceCycles(ulong cycles)
            => _owner._cycles = unchecked(_owner._cycles - checked((int)cycles));
        public bool UsesGuestFloatingEnvironment => false;

        public JitApi.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => JitApi.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, JitApi.FloatingEnvironment environment) { }
        public JitApi.StepResult HandleInterrupts() => new(0, JitApi.Exit.Dispatch, true);
        public JitApi.StepResult HandleFault() => throw new InvalidOperationException(SspConstants.StateError);

        public JitApi.CaptureResult Capture(JitApi.Key key)
        {
            ReadOnlyMemory<byte> code = _owner._bus.ProgramCode;
            if (code.Length != SspConstants.ProgramBytes) return new(JitApi.CaptureStatus.Unsupported, null);
            JitApi.IrBlock? block = new Ssp1601InstructionEmitter(key).Compile(code.Span);
            return block is null ? new(JitApi.CaptureStatus.Unsupported, null) : new(JitApi.CaptureStatus.Ready, block);
        }

        public JitApi.StepResult InterpretInstruction()
        {
            int before = _owner._cycles;
            _owner._pc = _owner.PortablePc;
            bool charged;
            try
            {
                charged = _owner.ExecuteAcquiredInstruction((int)_owner.Fetch());
                if (charged) _owner._cycles--;
            }
            finally { _owner.PortablePc = _owner._pc; }
            uint consumed = checked((uint)(before - _owner._cycles));
            // ShouldYield n’est pas évalué lorsque le budget est déjà épuisé.
            bool stop = charged && (_owner._cycles <= 0 || _owner._bus.ShouldYield);
            return new(consumed, stop ? JitApi.Exit.Stopped : JitApi.Exit.Dispatch, true);
        }

        public void AttachMemory(JitApi.MemoryContext context)
        {
            _memory = context;
            context.Map(SspConstants.InternalRamSpace, 0, new JitApi.FastPage
            {
                Host = StatePointer,
                Flags = JitApi.PageFlags.Read | JitApi.PageFlags.Write,
                ValidBytes = SspConstants.InternalRamBytes,
                PhysicalSpace = SspConstants.InternalRamSpace,
                PhysicalAddress = 0
            });
        }
        public void DetachMemory(JitApi.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }

        public JitApi.CallbackEffect ReadMemorySlow(JitApi.Access access, ulong address, Span<byte> bytes)
        {
            ValidateRam(access, address, bytes.Length);
            _owner._state.AsSpan((int)address, bytes.Length).CopyTo(bytes);
            return new(JitApi.CallbackResult.Completed);
        }
        public JitApi.CallbackEffect WriteMemorySlow(JitApi.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            ValidateRam(access, address, bytes.Length);
            bytes.CopyTo(_owner._state.AsSpan((int)address, bytes.Length));
            return new(JitApi.CallbackResult.Completed);
        }
        private static void ValidateRam(JitApi.Access access, ulong address, int length)
        {
            if (access.Space != SspConstants.InternalRamSpace || access.Bytes != sizeof(ushort) ||
                length != sizeof(ushort) || (address & 1) != 0 || address > SspConstants.InternalRamBytes - sizeof(ushort))
                throw new InvalidOperationException(SspConstants.StateError);
        }

        public JitApi.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<JitApi.Slot> arguments, out JitApi.Slot result)
        {
            result = default;
            _owner._pc = _owner.PortablePc;
            uint first = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            switch ((SspConstants.Helper)helper)
            {
                case SspConstants.Helper.ProgramRead: result.Low = _owner._bus.ReadProgramWord((ushort)first); break;
                case SspConstants.Helper.ExternalRead: result.Low = _owner._bus.ReadExternalRegister((int)first); break;
                case SspConstants.Helper.ExternalWrite: _owner._bus.WriteExternalRegister((int)first, (uint)arguments[1].Low); break;
                case SspConstants.Helper.AccumulatorLowRead: _owner._bus.AccumulatorLowRead((ushort)first); break;
                case SspConstants.Helper.StackRead: result.Low = _owner.ReadStack(); break;
                case SspConstants.Helper.StackWrite: _owner.WriteStack(first); break;
                case SspConstants.Helper.ShouldYield:
                    result.Low = _owner._cycles <= 0 || _programChanged || _owner._bus.ShouldYield ? 1UL : 0UL;
                    break;
                default: throw new InvalidOperationException(SspConstants.StateError);
            }
            return new(JitApi.CallbackResult.Completed);
        }

        internal void InvalidateProgram()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running)
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw new InvalidOperationException(SspConstants.StateError);
                _programChanged = true;
            }
            else EnsureIdle();
            _engine!.InvalidateCode();
        }

        internal void Run()
        {
            EnsureIdle();
            _running = true;
            try
            {
                do
                {
                    _programChanged = false;
                    JitApi.ExecutionResult result = _engine!.Run((ulong)_owner._cycles);
                    if (result.Reason is JitApi.Exit.Fault or JitApi.Exit.Halt or JitApi.Exit.Interrupt)
                        throw new InvalidOperationException(SspConstants.StateError);
                }
                while (_owner._cycles > 0 && !_owner._bus.ShouldYield);
            }
            finally
            {
                _owner._pc = _owner.PortablePc;
                _running = false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_running) throw new InvalidOperationException(SspConstants.StateError);
            if (_engine is not null) EnsureIdle();
            _disposed = true;
            try { _engine?.Dispose(); }
            finally
            {
                _engine = null;
                try { _lease?.Dispose(); }
                finally
                {
                    _lease = null;
                    if (_pin.IsAllocated) _pin.Free();
                }
            }
        }
    }
}
