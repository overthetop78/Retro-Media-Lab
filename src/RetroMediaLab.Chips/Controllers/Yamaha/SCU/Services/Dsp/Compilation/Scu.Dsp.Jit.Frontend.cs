using System.Buffers.Binary;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed unsafe class DspPortableFrontend : J.IFrontend, IDisposable
    {
        private static readonly J.FrontendContract Identity = new(new Guid(DspPortableFrontendId), 1, 1, 1);
        private static readonly J.HelperSignature[] Signatures =
        [new(null, [J.IrType.I32, J.IrType.I32]), new(null, [])];
        private static readonly J.MemoryLayout[] Layouts =
        [new(DspPortableDataSpace, DspPortableDataPageShift, DspPortableDataPageShift, true)];
        private readonly Scu _owner;
        private GCHandle _dataPin;
        private J.CompilationPool.Lease? _lease;
        private J.ExecutionEngine? _engine;
        private J.MemoryContext? _memory;
        private nint _hardware;
        private ulong _mode;
        private ulong _variant;
        private uint _remaining;
        private int _thread;
        private bool _executing;
        private bool _disposed;

        internal DspPortableFrontend(Scu owner, nint hardware)
        {
            _owner = owner;
            _hardware = hardware;
            _thread = Environment.CurrentManagedThreadId;
            bool adopted = false;
            try
            {
                _dataPin = GCHandle.Alloc(owner._dsp.MD, GCHandleType.Pinned);
                _lease = J.CompilationPool.Acquire();
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: true),
                    new J.RuntimePolicy(DspPortableHotThreshold, DspPortableRetryDispatches,
                        DspPortableMaximumBindings, J.CompilationPolicy.MaximumCompilers, DspPortableCodePageShift), Layouts);
                adopted = true;
            }
            finally { if (!adopted) Dispose(); }
        }

        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_executing) throw new InvalidOperationException(DspPortableStateError);
            int thread = Environment.CurrentManagedThreadId;
            if (thread == _thread) return;
            _engine!.TransferOwnership();
            _thread = thread;
        }
        internal void BindHardware(nint hardware)
        {
            EnsureIdle();
            if (hardware == 0) throw new InvalidOperationException(DspPortableStateError);
            _hardware = hardware;
        }
        internal void UnbindHardware()
        {
            if (_executing) throw new InvalidOperationException(DspPortableStateError);
            _hardware = 0;
        }
        internal void Invalidate()
        {
            if (_executing)
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw new InvalidOperationException(DspPortableStateError);
            }
            else EnsureIdle();
            _engine!.InvalidateCode();
        }
        internal void InvalidateWord(byte address)
        {
            if (_executing)
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw new InvalidOperationException(DspPortableStateError);
            }
            else EnsureIdle();
            _memory!.BeforePhysicalWrite(new J.Dependency(DspPortableProgramSpace,
                (ulong)address * sizeof(uint), sizeof(uint)));
        }
        internal void RequestStop() => _engine?.RequestStop();

        public J.FrontendContract Contract => Identity;
        public nint StatePointer => _hardware;
        public int StateBytes => DspHardwareStateBytes;
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        public J.Key GetKey() => new(_owner._dspHardware.PC, _mode, _variant);
        public void SetInstructionPoint(J.Key key) { }
        public void CommitKey(J.Key key)
        {
            if (key.Pc > DspProgramAddressMask) throw new InvalidOperationException(DspPortableStateError);
            _owner._dspHardware.PC = (byte)key.Pc;
            _mode = key.Mode;
            _variant = key.Variant;
        }
        public ulong CyclesUntilEvent => _remaining;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles > _remaining) throw new InvalidOperationException(DspPortableStateError);
            _remaining -= (uint)cycles;
        }
        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);
        public J.StepResult HandleFault() => throw new InvalidOperationException(DspPortableStateError);
        public J.CaptureResult Capture(J.Key key)
            => new(J.CaptureStatus.Ready, new DspPortableEmitter(key).Compile(_owner._dsp.ProgramRam));

        public J.StepResult InterpretInstruction()
        {
            uint instruction = (_mode & DspPortableFetchedMode) != 0
                ? (uint)_variant : _owner._dsp.ProgramRam[_owner._dspHardware.PC];
            _owner.ExecuteDspAcquiredInstruction(instruction);
            _mode &= ~DspPortableFetchedMode;
            _variant = 0;
            if (_remaining == 0) throw new InvalidOperationException(DspPortableStateError);
            _remaining--;
            bool stop = _owner._dspHardware.ProgControlPort.EX == 0 ||
                _mode >> DspPortableLengthShift == 1 || _owner._dmaQueue[0].Status == DmaStatusActive;
            return new(1, stop ? J.Exit.Stopped : J.Exit.Dispatch, true);
        }

        public void AttachMemory(J.MemoryContext context)
        {
            _memory = context;
            context.Map(DspPortableDataSpace, 0, new J.FastPage
            {
                Host = _dataPin.AddrOfPinnedObject(),
                Flags = J.PageFlags.Read | J.PageFlags.Write,
                ValidBytes = DspPortableDataBytes,
                PhysicalSpace = DspPortableDataSpace,
                PhysicalAddress = 0
            });
        }
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }
        private static void ValidateAccess(J.Access access, ulong address, int length)
        {
            if (access.Space != DspPortableDataSpace || access.Bytes != sizeof(uint) ||
                length != sizeof(uint) || (address & (sizeof(uint) - 1)) != 0 ||
                address > DspPortableDataBytes - sizeof(uint))
                throw new InvalidOperationException(DspPortableStateError);
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            ValidateAccess(access, address, bytes.Length);
            int index = (int)(address / sizeof(uint));
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, _owner._dsp.MD[index / DspDataBankWords, index % DspDataBankWords]);
            return new(J.CallbackResult.Completed);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            ValidateAccess(access, address, bytes.Length);
            int index = (int)(address / sizeof(uint));
            _owner._dsp.MD[index / DspDataBankWords, index % DspDataBankWords] = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            return new(J.CallbackResult.Completed);
        }
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            switch ((DspPortableHelper)helper)
            {
                case DspPortableHelper.Dma:
                    _owner.ExecuteCompiledDspDma((int)arguments[0].Low, (uint)arguments[1].Low);
                    break;
                case DspPortableHelper.EndInterrupt:
                    _owner.SendDspEnd();
                    break;
                default: throw new InvalidOperationException(DspPortableStateError);
            }
            return new(J.CallbackResult.Completed);
        }

        internal uint Execute(uint budget, int length, uint? acquired)
        {
            EnsureIdle();
            if (_hardware == 0 || budget == 0 ||
                length is not (1 or DspBudgetGroupInstructions or DspCompiledBlockLength) ||
                budget % (uint)length != 0 || acquired.HasValue && length != 1)
                throw new InvalidOperationException(DspPortableStateError);
            _remaining = budget;
            _mode = (ulong)length << DspPortableLengthShift;
            _variant = acquired.GetValueOrDefault();
            if (acquired.HasValue) _mode |= DspPortableFetchedMode;
            _executing = true;
            try
            {
                J.ExecutionResult result = _engine!.Run(budget);
                if (result.Reason is J.Exit.Fault or J.Exit.Halt or J.Exit.Interrupt)
                    throw new InvalidOperationException(DspPortableStateError);
                return budget - _remaining;
            }
            finally { _executing = false; }
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_executing) throw new InvalidOperationException(DspPortableStateError);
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
                    if (_dataPin.IsAllocated) _dataPin.Free();
                    _hardware = 0;
                }
            }
        }
    }
}
