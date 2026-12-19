using System.Buffers.Binary;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.CPU.Samsung.SSP1601;

public sealed partial class Ssp1601
{
    private sealed unsafe class PortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract Identity = new(new Guid(N.FrontendId), N.Revision, N.Revision, N.Revision);
        private static readonly J.HelperSignature[] Signatures =
        [
            new(J.IrType.I32, [J.IrType.I32]),
            new(J.IrType.I32, [J.IrType.I32]),
            new(null, [J.IrType.I32, J.IrType.I32]),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, []),
            new(null, [J.IrType.I32]),
            new(J.IrType.I32, [])
        ];
        private static readonly J.MemoryLayout[] Layouts =
        [new(N.InternalRamSpace, N.PageShift, N.PageShift, true)];
        private readonly Ssp1601 _owner;
        private GCHandle _pin;
        private J.CompilationPool.Lease? _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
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
                _lease = J.CompilationPool.Acquire();
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true, ForwardGuestState: false),
                    new J.RuntimePolicy(N.HotThreshold, N.RetryDispatches, N.MaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, N.CodePageShift), Layouts);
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
            if (_running) throw new InvalidOperationException(N.StateError);
            int thread = Environment.CurrentManagedThreadId;
            if (thread == _thread) return;
            _engine!.TransferOwnership();
            _thread = thread;
        }

        public J.FrontendContract Contract => Identity;
        public nint StatePointer => _pin.AddrOfPinnedObject();
        public int StateBytes => N.StateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => new(unchecked((ushort)_owner.PortablePc), 0, 0);
        public void SetInstructionPoint(J.Key key) => _owner._pc = _owner.PortablePc;
        public void CommitKey(J.Key key)
        {
            if (key.Mode != 0 || key.Variant != 0 || key.Pc > N.WordMask)
                throw new InvalidOperationException(N.StateError);
            if (unchecked((ushort)_owner.PortablePc) != key.Pc)
                throw new InvalidOperationException(N.StateError);
            _owner._pc = _owner.PortablePc;
        }
        public ulong CyclesUntilEvent => (ulong)Math.Max(0, _owner._cycles);
        public void AdvanceCycles(ulong cycles)
            => _owner._cycles = unchecked(_owner._cycles - checked((int)cycles));
        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);
        public J.StepResult HandleFault() => throw new InvalidOperationException(N.StateError);

        public J.CaptureResult Capture(J.Key key)
        {
            ReadOnlyMemory<byte> code = _owner._bus.ProgramCode;
            if (code.Length != N.ProgramBytes) return new(J.CaptureStatus.Unsupported, null);
            J.IrBlock? block = new Ssp1601InstructionEmitter(key).Compile(code.Span);
            return block is null ? new(J.CaptureStatus.Unsupported, null) : new(J.CaptureStatus.Ready, block);
        }

        public J.StepResult InterpretInstruction()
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
            return new(consumed, stop ? J.Exit.Stopped : J.Exit.Dispatch, true);
        }

        public void AttachMemory(J.MemoryContext context)
        {
            _memory = context;
            context.Map(N.InternalRamSpace, 0, new J.FastPage
            {
                Host = StatePointer,
                Flags = J.PageFlags.Read | J.PageFlags.Write,
                ValidBytes = N.InternalRamBytes,
                PhysicalSpace = N.InternalRamSpace,
                PhysicalAddress = 0
            });
        }
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }

        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            ValidateRam(access, address, bytes.Length);
            _owner._state.AsSpan((int)address, bytes.Length).CopyTo(bytes);
            return new(J.CallbackResult.Completed);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            ValidateRam(access, address, bytes.Length);
            bytes.CopyTo(_owner._state.AsSpan((int)address, bytes.Length));
            return new(J.CallbackResult.Completed);
        }
        private static void ValidateRam(J.Access access, ulong address, int length)
        {
            if (access.Space != N.InternalRamSpace || access.Bytes != sizeof(ushort) ||
                length != sizeof(ushort) || (address & 1) != 0 || address > N.InternalRamBytes - sizeof(ushort))
                throw new InvalidOperationException(N.StateError);
        }

        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            _owner._pc = _owner.PortablePc;
            uint first = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            switch ((N.Helper)helper)
            {
                case N.Helper.ProgramRead: result.Low = _owner._bus.ReadProgramWord((ushort)first); break;
                case N.Helper.ExternalRead: result.Low = _owner._bus.ReadExternalRegister((int)first); break;
                case N.Helper.ExternalWrite: _owner._bus.WriteExternalRegister((int)first, (uint)arguments[1].Low); break;
                case N.Helper.AccumulatorLowRead: _owner._bus.AccumulatorLowRead((ushort)first); break;
                case N.Helper.StackRead: result.Low = _owner.ReadStack(); break;
                case N.Helper.StackWrite: _owner.WriteStack(first); break;
                case N.Helper.ShouldYield:
                    result.Low = _owner._cycles <= 0 || _programChanged || _owner._bus.ShouldYield ? 1UL : 0UL;
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            return new(J.CallbackResult.Completed);
        }

        internal void InvalidateProgram()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running)
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw new InvalidOperationException(N.StateError);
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
                    J.ExecutionResult result = _engine!.Run((ulong)_owner._cycles);
                    if (result.Reason is J.Exit.Fault or J.Exit.Halt or J.Exit.Interrupt)
                        throw new InvalidOperationException(N.StateError);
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
            if (_running) throw new InvalidOperationException(N.StateError);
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
