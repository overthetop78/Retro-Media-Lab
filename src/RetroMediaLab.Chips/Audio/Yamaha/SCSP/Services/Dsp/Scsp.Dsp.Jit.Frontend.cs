using System.Buffers;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe class PortableFrontend : J.IFrontend, IDisposable
        {
            private readonly record struct View(nint Pointer, int Bytes, bool Writable);
            private static readonly J.FrontendContract Identity = new(new Guid(PortableFrontendId), 1, 1, 1);
            private static readonly J.MemoryLayout[] Layouts =
                Enum.GetValues<PortableSpace>().Where(space => space != PortableSpace.Program)
                    .Select(space => new J.MemoryLayout((ulong)space, space == PortableSpace.Ram ? PortableAddressBits : PortablePageShift, PortablePageShift, true)).ToArray();
            private readonly Dsp _owner;
            private readonly Dictionary<ulong, View> _views = [];
            private readonly List<GCHandle> _pins = [];
            private MemoryHandle _ramPin;
            private J.CompilationPool.Lease? _lease;
            private J.ExecutionEngine? _engine;
            private nint _context;
            private uint _point;
            private uint _remaining;
            private int _thread;
            private bool _running;
            private bool _disposed;
            internal bool ExecutedCold { get; private set; }

            internal PortableFrontend(Dsp owner, nint context)
            {
                _owner = owner;
                _context = context;
                _thread = Environment.CurrentManagedThreadId;
                bool adopted = false;
                try
                {
                    DspState state = owner._dsp;
                    Pin(PortableSpace.Temp, state.Temp, true);
                    Pin(PortableSpace.Mems, state.Mems, true);
                    Pin(PortableSpace.Mixs, state.Mixs, false);
                    Pin(PortableSpace.Exts, state.Exts, false);
                    Pin(PortableSpace.Coef, state.Coef, false);
                    Pin(PortableSpace.Madrs, state.Madrs, false);
                    Pin(PortableSpace.Effects, state.Efreg, true);
                    _ramPin = owner._soundRam.Pin();
                    _views.Add((ulong)PortableSpace.Ram, new((nint)_ramPin.Pointer, owner._soundRam.Length, true));
                    _lease = J.CompilationPool.Acquire();
                    _engine = _lease.Service.CreateEngine(this, Native.Platform.Current,
                        new J.CodeOptions(Optimize: true, FastMemory: true, DirectLinking: false),
                        new J.RuntimePolicy(PortableHotThreshold, PortableRetryDispatches, PortableMaximumBindings,
                            J.CompilationPolicy.MaximumCompilers, PortablePageShift), Layouts);
                    adopted = true;
                }
                finally { if (!adopted) Dispose(); }
            }

            private void Pin(PortableSpace space, Array array, bool writable)
            {
                GCHandle pin = GCHandle.Alloc(array, GCHandleType.Pinned);
                bool adopted = false;
                try
                {
                    _pins.Add(pin);
                    adopted = true;
                    _views.Add((ulong)space, new(pin.AddrOfPinnedObject(), Buffer.ByteLength(array), writable));
                }
                finally { if (!adopted) pin.Free(); }
            }
            private void EnsureIdle()
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_running) throw new InvalidOperationException(PortableStateError);
                int thread = Environment.CurrentManagedThreadId;
                if (thread == _thread) return;
                _engine!.TransferOwnership();
                _thread = thread;
            }
            internal void Invalidate() { EnsureIdle(); _engine!.InvalidateCode(); }
            internal void RequestStop() => _engine?.RequestStop();
            public J.FrontendContract Contract => Identity;
            public nint StatePointer => _context;
            public int StateBytes => Marshal.SizeOf<PortableContext>();
            public IReadOnlyList<J.HelperSignature> Helpers => Array.Empty<J.HelperSignature>();
            public J.Key GetKey() => new(_point, 0, 0);
            public void SetInstructionPoint(J.Key key) => _point = checked((uint)key.Pc);
            public void CommitKey(J.Key key)
            {
                if (key.Mode != 0 || key.Variant != 0 || key.Pc > PortableProgramSteps)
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
                if (key != new J.Key(0, 0, 0)) return new(J.CaptureStatus.Unsupported, null);
                ReadOnlySpan<byte> snapshot = MemoryMarshal.AsBytes(_owner._dsp.Mpro.AsSpan());
                return new(J.CaptureStatus.Ready, new PortableEmitter().Compile(_owner._decodedProgram, snapshot));
            }
            public J.StepResult InterpretInstruction()
            {
                if (_point != 0) throw new InvalidOperationException(PortableStateError);
                ExecutedCold = true;
                _owner.ExecuteInterpreter();
                _point = PortableProgramSteps;
                _remaining = 0;
                return new(PortableProgramSteps, J.Exit.Stopped, true);
            }
            public void AttachMemory(J.MemoryContext context)
            {
                foreach (var pair in _views)
                {
                    View view = pair.Value;
                    for (int offset = 0; offset < view.Bytes; offset += 1 << PortablePageShift)
                    {
                        context.Map(pair.Key, (ulong)offset, new J.FastPage
                        {
                            Host = view.Pointer + offset,
                            Flags = J.PageFlags.Read | (view.Writable ? J.PageFlags.Write : J.PageFlags.None),
                            ValidBytes = (uint)Math.Min(1 << PortablePageShift, view.Bytes - offset),
                            PhysicalSpace = pair.Key,
                            PhysicalAddress = (ulong)offset
                        });
                    }
                }
            }
            public void DetachMemory(J.MemoryContext context) { }
            private View Validate(J.Access access, ulong address, int length, bool write)
            {
                if (!_views.TryGetValue(access.Space, out View view) ||
                    length != access.Bytes || length is not (sizeof(ushort) or sizeof(uint)) ||
                    address > (ulong)view.Bytes || (ulong)length > (ulong)view.Bytes - address ||
                    (write && !view.Writable))
                    throw new InvalidOperationException(PortableStateError);
                return view;
            }
            public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
            {
                View view = Validate(access, address, bytes.Length, false);
                new ReadOnlySpan<byte>((void*)(view.Pointer + checked((int)address)), bytes.Length).CopyTo(bytes);
                return new(J.CallbackResult.Completed);
            }
            public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            {
                View view = Validate(access, address, bytes.Length, true);
                bytes.CopyTo(new Span<byte>((void*)(view.Pointer + checked((int)address)), bytes.Length));
                return new(J.CallbackResult.Completed);
            }
            public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
            {
                result = default;
                throw new InvalidOperationException(PortableStateError);
            }
            internal bool Execute(nint context)
            {
                EnsureIdle();
                _context = context;
                _point = 0;
                _remaining = PortableProgramSteps;
                ExecutedCold = false;
                _running = true;
                try
                {
                    J.ExecutionResult result = _engine!.Run(PortableProgramSteps);
                    if (_owner._disposeRequested) return true;
                    if (result.Reason != J.Exit.Stopped || _point != PortableProgramSteps || _remaining != 0)
                        throw new InvalidOperationException(PortableStateError);
                    return ExecutedCold;
                }
                finally { _context = 0; _running = false; }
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
                    finally
                    {
                        _lease = null;
                        try { _ramPin.Dispose(); }
                        finally
                        {
                            foreach (GCHandle pin in _pins)
                                if (pin.IsAllocated) pin.Free();
                            _pins.Clear();
                            _views.Clear();
                            _context = 0;
                        }
                    }
                }
            }
        }
    }
}
