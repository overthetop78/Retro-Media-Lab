using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed unsafe partial class PortableFrontend :
        Dynarec.IRegionFrontend, ISh2NativeServices, IDisposable
    {
        private readonly Sh2<TBus> _cpu;
        private readonly PortableStateLayout _layout;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _stateHandle;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _executingNative;
        private FetchWindow _fetch;
        private readonly Dictionary<ulong, uint> _sequences = [];

        internal bool TryIdentifySequence(ulong words, out uint id)
        {
            if (_sequences.TryGetValue(words, out id)) return true;
            if (_sequences.Count >= Math.Min(_cpu.CompiledBlockCacheCapacity, Sh2CompilationConstants.MaximumBindings)) return false;
            id = Sh2CompilationConstants.FirstSequenceId + (uint)_sequences.Count;
            _sequences.Add(words, id);
            return true;
        }

        internal void Remember(in FetchWindow fetch, uint address, ushort first, ulong clocks)
        {
            if (!fetch.NativeWords || fetch.Wait != 0 || _cpu._branch != 0 || _cpu.ObserveInstructions
                || _cpu.InterruptReady || Volatile.Read(ref _cpu._executionRequests) != 0
                || clocks == 0 || clocks > (uint.MaxValue >> Sh2CompilationConstants.CostShift)
                || (address & (Sh2CompilationConstants.WordPageBytes - 1)) > Sh2CompilationConstants.WordPageBytes - sizeof(ulong)
                || (ulong)(address - fetch.Start) + sizeof(ulong) > (uint)fetch.Memory.Length
                || fetch.Version != _cpu._bus.FetchMapVersion) return;

            // These heads need a live check for a wait loop, including the words after the load.
            if (_cpu.AccelerateIdleLoops && (first is Sh2ExecutionConstants.BranchToSelf
                or Sh2ExecutionConstants.BranchToPrevious or Sh2ExecutionConstants.Nop
                || Sh2InstructionSet.Decode(first) is Enums.Sh2InstructionKind.Movblg or Enums.Sh2InstructionKind.Movbl)) return;

            if (_chainStart != fetch.Start || !_chainSource.Equals(fetch.Memory))
            {
                foreach (Contracts.Sh2WordReadRegion view in _adoptedMap.WordRegions.Span)
                    if (view.Start == fetch.Start && view.Memory.Equals(fetch.Memory))
                    {
                        _chainStart = fetch.Start;
                        _chainSource = fetch.Memory;
                        break;
                    }
                if (_chainStart != fetch.Start || !_chainSource.Equals(fetch.Memory)) return;
            }

            int slot = (int)(address & Sh2CompilationConstants.ChainIndexMask);
            uint descriptor = _cpu._portableOpcode
                | ((uint)(_cpu._portableLength - 1) << Sh2CompilationConstants.LengthShift)
                | ((uint)clocks << Sh2CompilationConstants.CostShift);
            _chains![slot] = address | ((ulong)descriptor << (int)Sh2CompilationConstants.RegisterBits);
            _chains[slot + 1] = _cpu._portableWords;
        }
        private bool _resumeAfterRefresh;
        private bool _invalidated;
        private bool _disposed;

        internal PortableFrontend(Sh2<TBus> cpu)
        {
            _cpu = cpu;
            _layout = PortableStateLayout.For(cpu);
            try
            {
                _stateHandle = new(cpu._portableStatePointer);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution, Layouts);
                _services = Sh2NativeServices.Create();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    Dynarec.DispatchGeometry.Indexed(checked((int)Sh2CompilationConstants.AdvanceId + 1),
                        Sh2CompilationConstants.InstructionAlignmentShift),
                    Sh2CompilationConstants.ArenaBytes, false, false,
                    boundState: _stateHandle, boundServiceOwner: _serviceOwner,
                    maximumBindings: _cpu._compiledBlockCacheCapacity);
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Sh2CompilationConstants.FrontendId),
            Sh2CompilationConstants.FrontendRevision, _layout.Revision, Sh2CompilationConstants.HelperRevision);
        public int StateBytes => _layout.StateBytes;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running || _cpu._portableStatePointer == 0)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _stateHandle!.SetAddress(_cpu._portableStatePointer);
            PrepareReadViews();
            ApplyReadPageRefreshes();
            if (_invalidated) ApplyInvalidation();
            _cpu._chainEnabled = _chains is null ? 0u : 1u;
            _running = true;
        }
        internal void EndBatch()
        {
            _running = false;
            _stateHandle!.SetAddress(0);
        }
        internal void Invalidate()
        {
            EnsureOwner();
            _invalidated = true;
            _cpu._chainEnabled = 0;
            if (!_executingNative) ApplyInvalidation();
        }
        private void ApplyInvalidation()
        {
            _runtime!.Invalidate(Sh2CompilationConstants.OpcodeSpace, 0,
                1UL << Sh2CompilationConstants.DispatchAddressBits);
            _sequences.Clear();
            if (_chains is not null) Array.Clear(_chains);
            _chainSource = default;
            _invalidated = false;
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);

        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            var actual = _cpu.GetPortableKey();
            if (location.Pc == Sh2CompilationConstants.AdvanceAddress &&
                (actual.Variant & Sh2CompilationConstants.ChainedReadProfile) != 0 &&
                location == new Dynarec.TranslationLocation(Sh2CompilationConstants.AdvanceAddress, actual.Mode, actual.Variant, 0))
                return new PortableInstructionEmitter(_layout, location, 0, 1).CompileAdvance();
            if (location != actual)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            return new PortableInstructionEmitter(_layout, location, _cpu._portableWords, _cpu._portableLength).Compile();
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Sh2CompilationConstants.OpcodeSpace &&
                dependency.Length == sizeof(ushort) &&
                (dependency.Address == Sh2CompilationConstants.AdvanceAddress
                    ? dependency.Generation == Sh2CompilationConstants.FrontendRevision
                    : dependency.Address == _cpu.OpcodeAddress && dependency.Generation == _cpu._portableWords);

        internal void ExecuteSequence()
        {
            if (!_running) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            try
            {
                do
                {
                    _resumeAfterRefresh = false;
                    // Every instruction costs at least one clock. Fetch, bus waits and execution
                    // debit the real deadline independently of the native instruction counter.
                    if (_cpu.Cycles >= _cpu._executionEnd) break;
                    ulong maximum = _cpu._executionEnd - _cpu.Cycles;
                    if (!_cpu.PrepareInstruction(ref _fetch)) break;
                    Dynarec.NativeExecutionResult result;
                    _executingNative = true;
                    try
                    {
                        result = _runtime!.Run(_stateHandle!, StateBytes, _serviceOwner,
                            _cpu.GetPortableKey(), maximum, maximum, Dynarec.FloatingEnvironment.Default);
                    }
                    finally { _executingNative = false; }

                    if (_invalidated) ApplyInvalidation();
                    ApplyReadPageRefreshes();
                    if (_cpu._portableDisposePending) break;
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Executed == 0 ||
                        result.Executed + result.Remaining != maximum ||
                        result.Location != _cpu.GetPortableKey() ||
                        (Sh2CompilationConstants.Point)_cpu._portablePoint != Sh2CompilationConstants.Point.Complete)
                        throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                }
                while (_resumeAfterRefresh);
            }
            finally
            {
                _fetch = default;
                _cpu._portablePoint = (uint)Sh2CompilationConstants.Point.None;
                GC.KeepAlive(this);
            }
        }

        uint ISh2NativeServices.AdvanceInstruction()
        {
            if (!_cpu._portableDisposePending)
            {
                bool proceed = _cpu.CompleteInstruction();
                if (_cpu.ObserveInstructions)
                    _cpu._instructionObserver!.AfterInstruction(_cpu._portableFetchAddress, unchecked(_cpu.PC - 4));
                if (proceed && _cpu.Cycles < _cpu._executionEnd)
                {
                    if (_invalidated || _pendingReadPages.Count != 0)
                        _resumeAfterRefresh = true;
                    else if (_cpu.PrepareInstruction(ref _fetch))
                    {
                        _cpu.GetPortableKey();
                        return 1;
                    }
                }
            }
            _cpu._portablePoint = (uint)Sh2CompilationConstants.Point.Complete;
            _cpu.GetPortableKey();
            return 0;
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
            }
            finally
            {
                try { ReleaseReadViews(unmap: false); }
                catch (Exception error) { Record(error); }
                finally
                {
                    Release(_serviceOwner); _serviceOwner = null;
                    Release(_stateHandle); _stateHandle = null;
                    _disposed = true;
                }
            }
            if (failure is not null) throw failure;
            void Record(Exception error)
                => failure = failure is null ? error : new AggregateException(failure, error);
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { Record(error); }
            }
        }
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true)
            {
                if (address == 0) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                SetHandle(address);
            }
            internal void SetAddress(nint address) => SetHandle(address);
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend frontend) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(frontend, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
