using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed unsafe class DspPortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(new Guid(DspPortableFrontendId), 2, 1, 2);
        private readonly Scu _owner;
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly DspBorrowedState _state = new();
        private DspServiceOwner? _serviceOwner;
        private DspDataMemory? _data;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _executing;
        private bool _disposed;

        internal DspPortableFrontend(Scu owner, nint hardware)
        {
            _owner = owner;
            try
            {
                _state.Bind(hardware);
                _serviceOwner = new(this);
                _data = new(owner._dsp.MD);
                _execution = new();
                _memory = new(_execution,
                [
                    new(DspPortableDataSpace, DspPortableDataPageShift, DspPortableDataPageShift),
                    new(DspPortableProgramSpace, DspPortableProgramAddressBits, DspPortableCodePageShift)
                ]);
                _memory.MapRam(DspPortableDataSpace, 0, _data.Memory);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(DspPortableDispatchAddressBits, 0), DspPortableArenaBytes, false, false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => DspHardwareStateBytes;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
            => new DspPortableEmitter(location).Compile(_owner._dsp.ProgramRam);
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == DspPortableProgramSpace && dependency.Length == sizeof(uint) &&
               dependency.Address % sizeof(uint) == 0 &&
               dependency.Address / sizeof(uint) < DspProgramWords &&
               _owner._dsp.ProgramRam[(int)(dependency.Address / sizeof(uint))] == dependency.Generation;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(DspPortableStateError);
        }
        internal void BindHardware(nint hardware)
        {
            EnsureOwner();
            if (_executing || hardware == 0) throw new InvalidOperationException(DspPortableStateError);
            _state.Bind(hardware);
        }
        internal void UnbindHardware()
        {
            if (_executing) throw new InvalidOperationException(DspPortableStateError);
            _state.Bind(0);
        }
        internal void Invalidate()
        {
            EnsureOwner();
            _runtime!.Invalidate(DspPortableProgramSpace, 0, DspProgramWords * sizeof(uint));
        }
        internal void InvalidateWord(byte address)
        {
            EnsureOwner();
            _runtime!.Invalidate(DspPortableProgramSpace, (ulong)address * sizeof(uint), sizeof(uint));
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);

        internal uint Execute(uint budget, int length, uint? acquired)
        {
            EnsureOwner();
            if (_executing || _state.IsInvalid || budget == 0 ||
                length is not (1 or DspBudgetGroupInstructions or DspCompiledBlockLength) ||
                budget % (uint)length != 0 || acquired.HasValue && length != 1)
                throw new InvalidOperationException(DspPortableStateError);
            ulong mode = (ulong)length << DspPortableLengthShift;
            if (acquired.HasValue) mode |= DspPortableFetchedMode;
            var location = new Dynarec.TranslationLocation(_owner._dspHardware.PC, mode, acquired.GetValueOrDefault(), 0);
            ulong used = 0;
            _executing = true;
            try
            {
                do
                {
                    Dynarec.NativeExecutionResult result = _runtime!.Run(_state, StateBytes,
                        _serviceOwner, location, budget - used, budget - used, Dynarec.FloatingEnvironment.Default);
                    if (result.Reason is Dynarec.ExitReason.Fault or Dynarec.ExitReason.Unsupported or Dynarec.ExitReason.Interrupt)
                        throw new InvalidOperationException(DspPortableStateError);
                    used = checked(used + result.Executed);
                    if (used > budget) throw new InvalidOperationException(DspPortableStateError);
                    location = result.Location;
                    if (location.Continuation == 0) break;
                    if (used == budget) throw new InvalidOperationException(DspPortableStateError);
                }
                while (true);
                return (uint)used;
            }
            finally { _executing = false; GC.KeepAlive(this); }
        }

        private static DspPortableFrontend Owner(Dynarec.NativeContext* context)
            => DspServiceOwner.Resolve(context);

        private static Dynarec.ServiceSet CreateServices()
        {
            var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, true, false);
            var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
            return new([
                new((int)DspPortableHelper.Dma,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Dma,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)DspPortableHelper.EndInterrupt,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&EndInterrupt,
                    null, [], hardware, true),
                new((int)DspPortableHelper.ReadData,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadData,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)DspPortableHelper.WriteData,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteData,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true)
            ]);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void Dma(Dynarec.NativeContext* context, uint kind, uint instruction)
        {
            try { Owner(context)._owner.ExecuteCompiledDspDma((int)kind, instruction); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void EndInterrupt(Dynarec.NativeContext* context)
        {
            try { Owner(context)._owner.SendDspEnd(); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private static int DataIndex(ulong address)
        {
            if (address % sizeof(uint) != 0 || address > DspPortableDataBytes - sizeof(uint))
                throw new InvalidOperationException(DspPortableStateError);
            return (int)(address / sizeof(uint));
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadData(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                int index = DataIndex(address);
                return Owner(context)._owner._dsp.MD[index / DspDataBankWords, index % DspDataBankWords];
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteData(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                int index = DataIndex(address);
                Owner(context)._owner._dsp.MD[index / DspDataBankWords, index % DspDataBankWords] = value;
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_executing) throw new InvalidOperationException(DspPortableStateError);
            if (_runtime is not null) EnsureOwner();
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
                Release(_data); _data = null;
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state);
            }
            finally { _disposed = true; }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure ??= error; }
            }
        }

        // The chip owns this address and keeps its storage alive throughout Run().
        private sealed class DspBorrowedState : SafeHandle
        {
            internal DspBorrowedState() : base(0, true) { }
            public override bool IsInvalid => handle == 0;
            internal void Bind(nint address)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                SetHandle(address);
            }
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
    
        // Shared native images retain service code, never a particular chip instance.
        private sealed class DspServiceOwner : SafeHandle
        {
            internal DspServiceOwner(DspPortableFrontend owner) : base(0, true)
            {
                ArgumentNullException.ThrowIfNull(owner);
                SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            }
            public override bool IsInvalid => handle == 0;
            internal static DspPortableFrontend Resolve(Dynarec.NativeContext* context)
            {
                if (context == null || context->ServiceOwner == 0 ||
                    GCHandle.FromIntPtr(context->ServiceOwner).Target is not DspPortableFrontend owner)
                    throw new InvalidOperationException(DspPortableStateError);
                return owner;
            }
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free();
                handle = 0;
                return true;
            }
        }
    
        private sealed class DspDataMemory : MemoryManager<byte>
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
            internal DspDataMemory(Array array)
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
