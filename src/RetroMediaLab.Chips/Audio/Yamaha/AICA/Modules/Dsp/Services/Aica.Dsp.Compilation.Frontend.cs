using System.Runtime.ExceptionServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity =
            new(new Guid(PortableFrontendId), PortableFrontendRevision, PortableStateRevision, PortableServiceRevision);
        internal PortableFrontend(AicaDsp owner)
        {
            _owner = owner;
            _ramMask = _owner._aica.Port.RamMask;
            int ramBits = Math.Max(1, sizeof(uint) * 8 - System.Numerics.BitOperations.LeadingZeroCount(_ramMask));
            int ramPageShift = Math.Min(PortablePageShift, ramBits);
            bool initialized = false;
            Exception? initializationError = null;
            try
            {
                _state = new((nint)_owner.StateAddress);
                _serviceOwner = new(this);
                AddView(PortableSpace.Temporary, (nint)_owner.StateAddress, DspTemporaryEntries * sizeof(int), false);
                AddView(PortableSpace.Data, (nint)_owner._aica.Memory.DspData, sizeof(AicaDspData), false);
                AddView(PortableSpace.Ram, (nint)_owner._aica.Port.Ram, checked((int)(_ramMask + 1)), true);
                AddView(PortableSpace.SampleUnpack, SampleUnpackTable.Address,
                    (ushort.MaxValue + 1) * sizeof(int), false);
                _execution = new();
                _memory = new(_execution,
                [
                    new((ulong)PortableSpace.Temporary, PortablePageShift, PortablePageShift),
                    new((ulong)PortableSpace.Data, PortableDataAddressBits, PortableDataAddressBits),
                    new((ulong)PortableSpace.Ram, ramBits, ramPageShift),
                    new((ulong)PortableSpace.Program, PortablePageShift, PortablePageShift),
                    new((ulong)PortableSpace.SampleUnpack, PortableSampleTableBits, PortableSampleTableBits)
                ]);
                foreach (var pair in _views)
                {
                    int pageShift = pair.Key == PortableSpace.SampleUnpack
                        ? PortableSampleTableBits : pair.Key == PortableSpace.Data
                            ? PortableDataAddressBits : pair.Key == PortableSpace.Ram
                                ? ramPageShift : PortablePageShift;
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
                initialized = true;
            }
            catch (Exception error)
            {
                initializationError = error;
                throw;
            }
            finally
            {
                if (!initialized)
                {
                    try { Dispose(); }
                    catch (Exception cleanupError) when (initializationError is not null)
                    {
                        throw new AggregateException(initializationError, cleanupError);
                    }
                }
            }
        }

        internal void PrepareBatch()
        {
            if (_batchPrepared) return;
            EnsureIdle();
            if (_owner._aica.Port.RamMask != _ramMask ||
                _views[PortableSpace.Temporary].Storage.Address != (nint)_owner.StateAddress ||
                _views[PortableSpace.Data].Storage.Address != (nint)_owner._aica.Memory.DspData ||
                _views[PortableSpace.Ram].Storage.Address != (nint)_owner._aica.Port.Ram)
                throw new InvalidOperationException();
            _batchPrepared = true;
        }

        internal void EndBatch()
        {
            EnsureIdle();
            _batchPrepared = false;
        }

        internal void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _thread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException();
        }
        internal void Invalidate()
        {
            EnsureIdle();
            _programGeneration = checked(_programGeneration + 1);
            _runtime!.Invalidate((ulong)PortableSpace.Program, 0, DspProgramBytes);
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => sizeof(DspState);
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location.Pc >= DspProgramSteps || location.Pc % PortableBlockSteps != 0 ||
                location.Mode != _ramMask || location.Variant != 0 || location.MemoryView != 0 || location.Continuation != 0)
                throw new InvalidOperationException();
            return new PortableEmitter(location, _programGeneration).Compile(_owner.DecodedProgram);
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == (ulong)PortableSpace.Program && dependency.Address < DspProgramBytes && dependency.Length != 0 &&
                dependency.Length <= DspProgramBytes - dependency.Address && dependency.Generation == _programGeneration;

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
                    result.Location.Pc != DspProgramSteps || result.Executed != DspProgramSteps)
                    throw new InvalidOperationException();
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

        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
            Exception? failure = null;
            try
            {
                _batchPrepared = false;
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
            if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
    }
}
