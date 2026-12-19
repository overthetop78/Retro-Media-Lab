using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private sealed class PortableFrontend : J.IFrontend, IDisposable
    {
        private readonly record struct View(nint Pointer, uint Bytes);
        private static readonly J.FrontendContract Identity = new(new Guid(PortableFrontendId), 1, 1, 1);
        private readonly J.MemoryLayout[] _layouts;
        private readonly Dictionary<ulong, View> _views;
        private J.CompilationPool.Lease? _lease;
        private J.ExecutionEngine? _engine;
        private uint _point;
        private uint _remaining;
        private int _thread;
        private bool _running;
        private bool _disposed;
        private readonly uint _ramMask;

        internal PortableFrontend()
        {
            _thread = Environment.CurrentManagedThreadId;
            _ramMask = AicaInterface.RamMask;
            int ramBits = Math.Max(1, sizeof(uint) * 8 - System.Numerics.BitOperations.LeadingZeroCount(_ramMask));
            _layouts =
            [
                new((ulong)PortableSpace.State, PortablePageShift, PortablePageShift, true),
                new((ulong)PortableSpace.Data, PortableDataAddressBits, PortablePageShift, true),
                new((ulong)PortableSpace.Ram, ramBits, PortablePageShift, true)
            ];
            _views = new()
            {
                [(ulong)PortableSpace.State] = new((nint)StateAddress, (uint)sizeof(DspState)),
                [(ulong)PortableSpace.Data] = new((nint)AicaMemory.DspData, (uint)sizeof(AicaDspData)),
                [(ulong)PortableSpace.Ram] = new((nint)AicaInterface.Ram, checked(_ramMask + 1))
            };
            bool adopted = false;
            try
            {
                _lease = J.CompilationPool.Acquire();
                _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                    new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: false, ForwardGuestState: false),
                    new J.RuntimePolicy(PortableHotThreshold, PortableRetryDispatches, PortableMaximumBindings,
                        J.CompilationPolicy.MaximumCompilers, PortablePageShift), _layouts);
                adopted = true;
            }
            finally { if (!adopted) Dispose(); }
        }
        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running) throw new InvalidOperationException(PortableStateError);
            int thread = Environment.CurrentManagedThreadId;
            if (_thread == thread) return;
            _engine!.TransferOwnership();
            _thread = thread;
        }
        internal void Invalidate() { EnsureIdle(); _engine!.InvalidateCode(); }
        internal void RequestStop() => _engine?.RequestStop();
        public J.FrontendContract Contract => Identity;
        public nint StatePointer => (nint)StateAddress;
        public int StateBytes => sizeof(DspState);
        public IReadOnlyList<J.HelperSignature> Helpers => Array.Empty<J.HelperSignature>();
        public J.Key GetKey() => new(_point, _ramMask, 0);
        public void SetInstructionPoint(J.Key key) => _point = checked((uint)key.Pc);
        public void CommitKey(J.Key key)
        {
            if (key.Mode != _ramMask || key.Variant != 0 || key.Pc > PortableSteps)
                throw new InvalidOperationException(PortableStateError);
            _point = (uint)key.Pc;
        }
        public ulong CyclesUntilEvent => _remaining;
        public void AdvanceCycles(ulong cycles)
        {
            if (cycles > _remaining) throw new InvalidOperationException(PortableStateError);
            _remaining -= (uint)cycles;
        }
        public bool UsesGuestFloatingEnvironment => false;

        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, true);
        public J.StepResult HandleFault() => throw new InvalidOperationException(PortableStateError);
        public J.CaptureResult Capture(J.Key key)
        {
            if (key != new J.Key(0, _ramMask, 0)) return new(J.CaptureStatus.Unsupported, null);
            var snapshot = new ReadOnlySpan<byte>(AicaMemory.DspData->MPRO, PortableProgramBytes);
            return new(J.CaptureStatus.Ready, new PortableEmitter(key).Compile(DecodedProgram, snapshot));
        }
        public J.StepResult InterpretInstruction()
        {
            if (_point != 0) throw new InvalidOperationException(PortableStateError);
            RunInterpreterStep();
            _point = PortableSteps;
            _remaining = 0;
            return new(PortableSteps, J.Exit.Stopped, true);
        }
        public void AttachMemory(J.MemoryContext context)
        {
            foreach (var pair in _views)
            {
                View view = pair.Value;
                if (view.Pointer == 0 || view.Bytes == 0) throw new InvalidOperationException(PortableStateError);
                for (uint offset = 0; offset < view.Bytes; offset += 1u << PortablePageShift)
                {
                    context.Map(pair.Key, offset, new J.FastPage
                    {
                        Host = view.Pointer + checked((int)offset),
                        Flags = J.PageFlags.Read | J.PageFlags.Write,
                        ValidBytes = Math.Min(1u << PortablePageShift, view.Bytes - offset),
                        PhysicalSpace = pair.Key,
                        PhysicalAddress = offset
                    });
                }
            }
        }
        public void DetachMemory(J.MemoryContext context) { }
        private View Validate(J.Access access, ulong address, int bytes)
        {
            if (!_views.TryGetValue(access.Space, out View view) || bytes != access.Bytes ||
                bytes is not (sizeof(ushort) or sizeof(uint)) || address > view.Bytes ||
                (ulong)bytes > view.Bytes - address)
                throw new InvalidOperationException(PortableStateError);
            return view;
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            View view = Validate(access, address, bytes.Length);
            new ReadOnlySpan<byte>((void*)(view.Pointer + checked((int)address)), bytes.Length).CopyTo(bytes);
            return new(J.CallbackResult.Completed);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            View view = Validate(access, address, bytes.Length);
            bytes.CopyTo(new Span<byte>((void*)(view.Pointer + checked((int)address)), bytes.Length));
            return new(J.CallbackResult.Completed);
        }
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            throw new InvalidOperationException(PortableStateError);
        }
        internal void Execute()
        {
            EnsureIdle();
            if (AicaInterface.RamMask != _ramMask ||
                _views[(ulong)PortableSpace.Data].Pointer != (nint)AicaMemory.DspData ||
                _views[(ulong)PortableSpace.Ram].Pointer != (nint)AicaInterface.Ram)
                throw new InvalidOperationException(PortableStateError);
            _point = 0;
            _remaining = PortableSteps;
            _running = true;
            try
            {
                J.ExecutionResult result = _engine!.Run(PortableSteps);
                if (_termRequested) return;
                if (result.Reason != J.Exit.Stopped || _point != PortableSteps || _remaining != 0)
                    throw new InvalidOperationException(PortableStateError);
            }
            finally { _running = false; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            if (_running) throw new InvalidOperationException(PortableStateError);
            if (_engine is not null) EnsureIdle();
            _disposed = true;
            try { _engine?.Dispose(); }
            finally
            {
                _engine = null;
                try { _lease?.Dispose(); }
                finally { _lease = null; _views.Clear(); }
            }
        }
    }
}
