using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private sealed class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly AicaDsp _owner;
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity =
            new(new Guid(PortableFrontendId), 6, 3, 1);
        private readonly record struct View(BorrowedMemory Storage, bool Word);
        private readonly Dictionary<PortableSpace, View> _views = [];
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly uint _ramMask;
        private BorrowedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private ulong _programGeneration;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(AicaDsp owner)
        {
            _owner = owner;
            _ramMask = _owner._aica.Port.RamMask;
            int ramBits = Math.Max(1, sizeof(uint) * 8 - System.Numerics.BitOperations.LeadingZeroCount(_ramMask));
            try
            {
                _state = new((nint)_owner.StateAddress);
                _serviceOwner = new(this);
                AddView(PortableSpace.State, (nint)_owner.StateAddress, sizeof(DspState), false);
                AddView(PortableSpace.Data, (nint)_owner._aica.Memory.DspData, sizeof(AicaDspData), false);
                AddView(PortableSpace.Ram, (nint)_owner._aica.Port.Ram, checked((int)(_ramMask + 1)), true);
                AddView(PortableSpace.SampleUnpack, SampleUnpackTable.Address,
                    (ushort.MaxValue + 1) * sizeof(int), false);
                _execution = new();
                _memory = new(_execution,
                [
                    new((ulong)PortableSpace.State, PortablePageShift, PortablePageShift),
                    new((ulong)PortableSpace.Data, PortableDataAddressBits, PortableDataAddressBits),
                    new((ulong)PortableSpace.Ram, ramBits, PortablePageShift),
                    new((ulong)PortableSpace.Program, PortablePageShift, PortablePageShift),
                    new((ulong)PortableSpace.SampleUnpack, PortableSampleTableBits, PortableSampleTableBits)
                ]);
                foreach (var pair in _views)
                {
                    int pageShift = pair.Key == PortableSpace.SampleUnpack
                        ? PortableSampleTableBits : pair.Key == PortableSpace.Data
                            ? PortableDataAddressBits : PortablePageShift;
                    int pageBytes = 1 << pageShift;
                    Memory<byte> memory = pair.Value.Storage.Memory;
                    for (int offset = 0; offset < memory.Length; offset += pageBytes)
                    {
                        Memory<byte> page = memory.Slice(offset, Math.Min(pageBytes, memory.Length - offset));
                        if (pair.Key == PortableSpace.SampleUnpack)
                            _memory.MapRom((ulong)pair.Key, (ulong)offset, page);
                        else
                            _memory.MapRam((ulong)pair.Key, (ulong)offset, page);
                    }
                }
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(PortablePageShift, 0), PortableArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void AddView(PortableSpace space, nint address, int bytes, bool word)
        {
            var storage = new BorrowedMemory(address, bytes);
            bool adopted = false;
            try { _views.Add(space, new(storage, word)); adopted = true; }
            finally { if (!adopted) ((IDisposable)storage).Dispose(); }
        }

        private bool _batchPrepared;

        internal void PrepareBatch()
        {
            if (_batchPrepared) return;
            EnsureIdle();
            if (_owner._aica.Port.RamMask != _ramMask ||
                _views[PortableSpace.State].Storage.Address != (nint)_owner.StateAddress ||
                _views[PortableSpace.Data].Storage.Address != (nint)_owner._aica.Memory.DspData ||
                _views[PortableSpace.Ram].Storage.Address != (nint)_owner._aica.Port.Ram)
                throw new InvalidOperationException(PortableStateError);
            _batchPrepared = true;
        }

        internal void EndBatch()
        {
            EnsureIdle();
            _batchPrepared = false;
        }

        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _thread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(PortableStateError);
        }
        internal void Invalidate()
        {
            EnsureIdle();
            _programGeneration = checked(_programGeneration + 1);
            _runtime!.Invalidate((ulong)PortableSpace.Program, 0, PortableProgramBytes);
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => sizeof(DspState);
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location.Pc >= PortableSteps || location.Pc % PortableBlockSteps != 0 ||
                location.Mode != _ramMask || location.Variant != 0 || location.MemoryView != 0 || location.Continuation != 0)
                throw new InvalidOperationException(PortableStateError);
            return new PortableEmitter(location, _programGeneration).Compile(_owner.DecodedProgram,
                new ReadOnlySpan<byte>(_owner._aica.Memory.DspData->MPRO, PortableProgramBytes));
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == (ulong)PortableSpace.Program && dependency.Address < PortableProgramBytes && dependency.Length != 0 &&
                dependency.Length <= PortableProgramBytes - dependency.Address && dependency.Generation == _programGeneration;

        internal void Execute()
        {
            EnsureIdle();
            bool standalone = !_batchPrepared;
            if (standalone) PrepareBatch();
            _running = true;
            try
            {
                Dynarec.NativeExecutionResult result = _runtime!.Run(
                    _state!, StateBytes, _serviceOwner,
                    new(0, _ramMask, 0, 0), Dynarec.FloatingEnvironment.Default);
                if (_owner._termRequested) return;
                if (result.Reason != Dynarec.ExitReason.Stop ||
                    result.Location.Pc != PortableSteps || result.Executed != PortableSteps)
                    throw new InvalidOperationException(PortableStateError);
            }
            finally
            {
                try
                {
                    _running = false;
                    if (standalone) EndBatch();
                }
                finally { GC.KeepAlive(this); }
            }
        }

        private uint Read(PortableSpace space, ulong address)
        {
            View view = Validate(space, address);
            ReadOnlySpan<byte> memory = view.Storage.GetSpan().Slice((int)address);
            return view.Word ? BinaryPrimitives.ReadUInt16LittleEndian(memory) : BinaryPrimitives.ReadUInt32LittleEndian(memory);
        }
        private void Write(PortableSpace space, ulong address, uint value)
        {
            View view = Validate(space, address);
            Span<byte> memory = view.Storage.GetSpan().Slice((int)address);
            if (view.Word) BinaryPrimitives.WriteUInt16LittleEndian(memory, (ushort)value);
            else BinaryPrimitives.WriteUInt32LittleEndian(memory, value);
        }
        private View Validate(PortableSpace space, ulong address)
        {
            if (!_views.TryGetValue(space, out View view)) throw new InvalidOperationException(PortableStateError);
            int bytes = view.Word ? sizeof(ushort) : sizeof(uint);
            if (address > (ulong)view.Storage.Length || (ulong)bytes > (ulong)view.Storage.Length - address)
                throw new InvalidOperationException(PortableStateError);
            return view;
        }
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend owner)
                throw new InvalidOperationException(PortableStateError);
            return owner;
        }
        private static Dynarec.ServiceSet CreateServices()
        {
            var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
            return new([
                new(ReadService(PortableSpace.State), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadState,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new(WriteService(PortableSpace.State), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteState,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new(ReadService(PortableSpace.Data), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadData,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new(WriteService(PortableSpace.Data), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteData,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new(ReadService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRam,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new(WriteService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRam,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadState(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.State, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteState(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.State, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadData(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.Data, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteData(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.Data, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadRam(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.Ram, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteRam(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.Ram, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
            Exception? failure = null;
            try
            {
                EndBatch();
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
                foreach (View view in _views.Values) Release(view.Storage);
                _views.Clear();
            }
            finally
            {
                try { Release(_serviceOwner); _serviceOwner = null; }
                finally { Release(_state); _state = null; _disposed = true; }
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true) => SetHandle(address);
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free(); handle = 0; return true;
            }
        }
        // AICA owns these stable buffers. The view never frees borrowed storage.
        private sealed class BorrowedMemory : MemoryManager<byte>
        {
            internal nint Address { get; private set; }
            internal int Length { get; }
            internal BorrowedMemory(nint address, int length)
            {
                if (address == 0 || length <= 0) throw new InvalidOperationException(PortableStateError);
                Address = address; Length = length;
            }
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(Address == 0, this);
                return new((void*)Address, Length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(Address == 0, this);
                if ((uint)elementIndex > (uint)Length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)Address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => Address = 0;
        }
    }
}
