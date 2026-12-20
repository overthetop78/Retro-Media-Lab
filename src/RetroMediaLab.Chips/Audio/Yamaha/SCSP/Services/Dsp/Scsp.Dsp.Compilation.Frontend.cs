using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
        {
            private readonly record struct View(Memory<byte> Memory, bool Word, bool Writable);
            internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(new Guid(PortableFrontendId), 2, 1, 2);
            private readonly Dsp _owner;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private readonly Dictionary<PortableSpace, View> _views = new();
            private readonly List<PinnedView> _pins = new();
            private readonly ContextAddress _context = new();
            private ServiceContext? _serviceContext;
            private Dynarec.ExecutionStorage? _execution;
            private Dynarec.GuestMemory? _memory;
            private Dynarec.ServiceSet? _services;
            private Dynarec.NativeRuntime? _runtime;
            private ulong _programGeneration = 1;
            private bool _running;
            private bool _disposed;

            internal PortableFrontend(Dsp owner, nint context)
            {
                _owner = owner;
                try
                {
                    _context.Bind(context);
                    _serviceContext = new(this);
                    DspState state = owner._dsp;
                    Pin(PortableSpace.Temp, state.Temp, false, true);
                    Pin(PortableSpace.Mems, state.Mems, false, true);
                    Pin(PortableSpace.Mixs, state.Mixs, false, false);
                    Pin(PortableSpace.Exts, state.Exts, true, false);
                    Pin(PortableSpace.Coef, state.Coef, true, false);
                    Pin(PortableSpace.Madrs, state.Madrs, true, false);
                    Pin(PortableSpace.Effects, state.Efreg, true, true);
                    _views.Add(PortableSpace.Ram, new(owner._soundRam, true, true));
                    _execution = new();
                    Dynarec.MemorySpaceSpec[] spaces = Enum.GetValues<PortableSpace>()
                        .Select(space => new Dynarec.MemorySpaceSpec((ulong)space,
                            space == PortableSpace.Ram ? PortableAddressBits : PortablePageShift, PortablePageShift))
                        .ToArray();
                    _memory = new(_execution, spaces);
                    foreach (var pair in _views)
                    {
                        View view = pair.Value;
                        for (int offset = 0; offset < view.Memory.Length; offset += 1 << PortablePageShift)
                        {
                            Memory<byte> page = view.Memory.Slice(offset, Math.Min(1 << PortablePageShift, view.Memory.Length - offset));
                            if (view.Writable) _memory.MapRam((ulong)pair.Key, (ulong)offset, page);
                            else _memory.MapRom((ulong)pair.Key, (ulong)offset, page);
                        }
                    }
                    _services = CreateServices();
                    _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                        new(PortablePageShift, 0), PortableArenaBytes, false, false);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            private void Pin(PortableSpace space, Array array, bool word, bool writable)
            {
                var pin = new PinnedView(array);
                bool adopted = false;
                try
                {
                    _pins.Add(pin);
                    adopted = true;
                    _views.Add(space, new(pin.Memory, word, writable));
                }
                finally { if (!adopted) ((IDisposable)pin).Dispose(); }
            }
            private void EnsureIdle()
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_running) throw new InvalidOperationException(PortableStateError);
                if (_thread != Environment.CurrentManagedThreadId)
                    throw new InvalidOperationException(PortableStateError);
            }
            internal void Invalidate()
            {
                EnsureIdle();
                _programGeneration = checked(_programGeneration + 1);
                _runtime!.Invalidate((ulong)PortableSpace.Program, 0, PortableProgramSteps * sizeof(ulong));
            }
            internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
            public Dynarec.TranslationIdentity Identity => FrontendIdentity;
            public int StateBytes => Marshal.SizeOf<PortableContext>();
            public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
            {
                if (location != new Dynarec.TranslationLocation(0, 0, 0, 0))
                    throw new InvalidOperationException(PortableStateError);
                return new PortableEmitter(_programGeneration).Compile(_owner._decodedProgram,
                    MemoryMarshal.AsBytes(_owner._dsp.Mpro.AsSpan()));
            }
            public bool IsCurrent(Dynarec.CodeDependency dependency)
                => dependency.Space == (ulong)PortableSpace.Program && dependency.Address == 0 &&
                    dependency.Length == PortableProgramSteps * sizeof(ulong) && dependency.Generation == _programGeneration;

            internal void Execute(nint context)
            {
                EnsureIdle();
                if (context == 0) throw new InvalidOperationException(PortableStateError);
                _context.Bind(context);
                _running = true;
                try
                {
                    Dynarec.NativeExecutionResult result = _runtime!.Run(_context, StateBytes,
                        _serviceContext, new(0, 0, 0, 0), PortableProgramSteps, PortableProgramSteps,
                        Dynarec.FloatingEnvironment.Default);
                    if (_owner._disposeRequested) return;
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Location.Pc != PortableProgramSteps ||
                        result.Executed != PortableProgramSteps || result.Remaining != 0)
                        throw new InvalidOperationException(PortableStateError);
                }
                finally { _context.Bind(0); _running = false; GC.KeepAlive(this); }
            }

            private uint Read(PortableSpace space, ulong address)
            {
                View view = Validate(space, address, false);
                ReadOnlySpan<byte> bytes = view.Memory.Span.Slice((int)address);
                return view.Word ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            }
            private void Write(PortableSpace space, ulong address, uint value)
            {
                View view = Validate(space, address, true);
                Span<byte> bytes = view.Memory.Span.Slice((int)address);
                if (view.Word) BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
                else BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            }
            private View Validate(PortableSpace space, ulong address, bool write)
            {
                if (!_views.TryGetValue(space, out View view) || write && !view.Writable)
                    throw new InvalidOperationException(PortableStateError);
                int bytes = view.Word ? sizeof(ushort) : sizeof(uint);
                if (address % (ulong)bytes != 0 || address > (ulong)view.Memory.Length ||
                    (ulong)bytes > (ulong)view.Memory.Length - address)
                    throw new InvalidOperationException(PortableStateError);
                return view;
            }

            public void Dispose()
            {
                if (_disposed) return;
                if (_running) throw new InvalidOperationException(PortableStateError);
                if (_runtime is not null) EnsureIdle();
                Exception? failure = null;
                try
                {
                    Release(_runtime); _runtime = null;
                    Release(_memory); _memory = null;
                    Release(_services); _services = null;
                    Release(_execution); _execution = null;
                    foreach (PinnedView pin in _pins) Release(pin);
                    _pins.Clear(); _views.Clear();
                    Release(_serviceContext); _serviceContext = null;
                    Release(_context);
                }
                finally { _disposed = true; }
                if (failure is not null) throw failure;
                void Release(IDisposable? item)
                {
                    try { item?.Dispose(); }
                    catch (Exception error) { failure ??= error; }
                }
            }
            private static Dynarec.ServiceSet CreateServices()
            {
                var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty, Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
                var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty, Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
                return new([
                    new(ReadService(PortableSpace.Temp), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadTemp, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Temp), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteTemp, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Mems), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMems, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Mems), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMems, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Mixs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMixs, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Mixs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMixs, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Exts), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadExts, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Exts), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteExts, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Coef), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadCoef, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Coef), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteCoef, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Madrs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMadrs, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Madrs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMadrs, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Effects), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadEffects, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Effects), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteEffects, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRam, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRam, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                ]);
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadTemp(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Temp, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteTemp(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Temp, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMems(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Mems, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMems(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Mems, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMixs(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Mixs, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMixs(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Mixs, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadExts(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Exts, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteExts(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Exts, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadCoef(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Coef, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteCoef(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Coef, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMadrs(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Madrs, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMadrs(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Madrs, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadEffects(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Effects, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteEffects(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Effects, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadRam(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Ram, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteRam(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Ram, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            // The chip owns this address and keeps its storage alive throughout Run().
            private sealed class ContextAddress : SafeHandle
            {
                internal ContextAddress() : base(0, true) { }
                public override bool IsInvalid => handle == 0;
                internal void Bind(nint address)
                {
                    ObjectDisposedException.ThrowIf(IsClosed, this);
                    SetHandle(address);
                }
                protected override bool ReleaseHandle() { handle = 0; return true; }
            }
        
            // Shared native images retain service code, never a particular chip instance.
            private sealed class ServiceContext : SafeHandle
            {
                internal ServiceContext(PortableFrontend owner) : base(0, true)
                {
                    ArgumentNullException.ThrowIfNull(owner);
                    SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
                }
                public override bool IsInvalid => handle == 0;
                internal static PortableFrontend Resolve(Dynarec.NativeContext* context)
                {
                    if (context == null || context->ServiceOwner == 0 ||
                        GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend owner)
                        throw new InvalidOperationException(PortableStateError);
                    return owner;
                }
                protected override bool ReleaseHandle()
                {
                    GCHandle.FromIntPtr(handle).Free();
                    handle = 0;
                    return true;
                }
            }
        
            private sealed class PinnedView : MemoryManager<byte>
            {
                private sealed class ArrayStorage : SafeHandle
                {
                    private GCHandle _pin;
                    internal ArrayStorage(Array array) : base(0, true)
                    {
                        _pin = GCHandle.Alloc(array, GCHandleType.Pinned);
                        SetHandle(_pin.AddrOfPinnedObject());
                    }
                    public override bool IsInvalid => handle == 0;
                    protected override bool ReleaseHandle()
                    {
                        _pin.Free();
                        handle = 0;
                        return true;
                    }
                }
        
                private readonly ArrayStorage _storage;
                private readonly int _bytes;
                internal PinnedView(Array array)
                {
                    ArgumentNullException.ThrowIfNull(array);
                    _bytes = Buffer.ByteLength(array);
                    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_bytes);
                    _storage = new(array);
                }
                public override Span<byte> GetSpan()
                {
                    ObjectDisposedException.ThrowIf(_storage.IsClosed, this);
                    return new((void*)_storage.DangerousGetHandle(), _bytes);
                }
                public override MemoryHandle Pin(int elementIndex = 0)
                {
                    if ((uint)elementIndex > (uint)_bytes)
                        throw new ArgumentOutOfRangeException(nameof(elementIndex));
                    bool acquired = false;
                    _storage.DangerousAddRef(ref acquired);
                    return new((byte*)_storage.DangerousGetHandle() + elementIndex, default, this);
                }
                public override void Unpin() => _storage.DangerousRelease();
                protected override void Dispose(bool disposing) => _storage.Dispose();
            }
        }
    }
}
