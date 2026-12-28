using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
            new Guid(CompilationConstants.FrontendId), CompilationConstants.FrontendRevision,
            CompilationConstants.StateRevision, CompilationConstants.HelperRevision);
        internal PortableFrontend(Arm7Di cpu)
        {
            _cpu = cpu;
            bool initialized = false;
            Exception? initializationError = null;
            try
            {
                _state = new((nint)_cpu.RegisterAddress);
                _serviceOwner = new(this);
                _execution = new();
                // Code is checked before execution. RAM data uses the existing native
                // memory path; unmapped register addresses retain their typed services.
                int ramBits = System.Numerics.BitOperations.Log2(_cpu._aica.Port.RamMask + 1);
                _memory = new(_execution,
                [
                    new(CompilationConstants.GuestMemorySpace, CompilationConstants.GuestAddressBits,
                        CompilationConstants.MemoryPageShift),
                    new(CompilationConstants.DataMemorySpace, CompilationConstants.GuestAddressBits,
                        CompilationConstants.MemoryPageShift),
                    new(CompilationConstants.DataReadSpace, ramBits, ramBits)
                ]);
                _code = new BorrowedCode((nint)_cpu._aica.Port.Ram, checked((int)(_cpu._aica.Port.RamMask + 1)));
                for (int offset = 0; offset < _code.GetSpan().Length; offset += 1 << CompilationConstants.MemoryPageShift)
                    _memory.MapRom(CompilationConstants.GuestMemorySpace, (ulong)offset,
                        _code.Memory.Slice(offset, Math.Min(1 << CompilationConstants.MemoryPageShift, _code.GetSpan().Length - offset)));
                _memory.MapRom(CompilationConstants.DataReadSpace, 0, _code.Memory);
                int pageBytes = 1 << CompilationConstants.MemoryPageShift;
                for (uint address = 0; address < CompilationConstants.RamWindowBytes; address += (uint)pageBytes)
                {
                    int offset = checked((int)(address & _cpu._aica.Port.RamMask));
                    _memory.MapRam(CompilationConstants.DataMemorySpace, address,
                        _code.Memory.Slice(offset, Math.Min(pageBytes, _code.GetSpan().Length - offset)));
                }
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(CompilationConstants.GuestAddressBits, 0), CompilationConstants.ArenaBytes, false, false,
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

        internal void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException();
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException();
            _running = true;
        }
        internal void EndBatch()
        {
            EnsureOwner();
            _running = false;
        }
        internal void Invalidate()
        {
            EnsureOwner();
            if (_running) _invalidatePending = true;
            else _runtime!.Invalidate(CompilationConstants.GuestMemorySpace, 0, CompilationConstants.GuestAddressSpan);
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => CompilationConstants.StateBytes;
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.IrRegion Translate(
            Dynarec.TranslationLocation location,
            Dynarec.GuestMemory memory)
        {
            Dynarec.TranslationLocation current = _cpu.GetPortableKey();
            if (location != current ||
                location.MemoryView != 0 || location.Continuation != 0 ||
                (PortablePoint)
                    (location.Mode & CompilationConstants.PointMask) !=
                    PortablePoint.Execute)
            {
                var error = new InvalidOperationException();
                error.Data[nameof(location)] = location;
                error.Data[nameof(current)] = current;
                throw error;
            }

            var opcodes = new List<uint>(CompilationConstants.BlockInstructions);
            for (int i = 0; i < CompilationConstants.BlockInstructions; i++)
            {
                uint address = unchecked((uint)location.Pc +
                    (uint)(i * CompilationConstants.InstructionBytes));
                if (i != 0 && _runtime!.HasEntry(
                    new(address, location.Mode, location.Variant, 0)))
                    break;

                uint opcode = _cpu.CPUReadMemoryQuick(address);
                opcodes.Add(opcode);
                uint group = (opcode >> 25) & 7;
                bool store =
                    ((opcode & 0x0C100000u) == 0x04000000u) ||
                    ((opcode & 0x0E100000u) == 0x08000000u) ||
                    ((opcode & 0x0FB00FF0u) == 0x01000090u);

                if (store || group >= 4 || ((opcode >> 12) & 15) == 15 ||
                    (opcode & 0x0F900000u) == 0x01000000u)
                    break;
            }
            return new PortableInstructionEmitter(
                location, opcodes.ToArray(), _cpu._aica.Port.RamMask).Compile();
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == CompilationConstants.GuestMemorySpace &&
                dependency.Address <= uint.MaxValue &&
                dependency.Length == CompilationConstants.InstructionBytes &&
                dependency.Generation == _cpu.CPUReadMemoryQuick((uint)dependency.Address);

        internal void ExecuteBody(uint address)
        {
            EnsureOwner();
            if (!_running) throw new InvalidOperationException();
            _cpu.PortableWord(CompilationConstants.FetchWord) = address;
            _cpu.PortableWord(CompilationConstants.PointWord) = (uint)PortablePoint.Execute;
            try
            {
                while (!_cpu._portableTermPending)
                {
                    Dynarec.TranslationLocation location = _cpu.GetPortableKey();
                    Dynarec.NativeExecutionResult result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                        location, Dynarec.FloatingEnvironment.Default);
                    if (_cpu._portableTermPending) return;
                    if (result.Reason == Dynarec.ExitReason.Invalidated)
                    {
                        _runtime.Invalidate(CompilationConstants.GuestMemorySpace,
                            _cpu.PortableWord(CompilationConstants.FetchWord) & _cpu._aica.Port.RamMask,
                            CompilationConstants.InstructionBytes);
                        continue;
                    }
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Executed == 0 ||
                        result.Location != _cpu.GetPortableKey() ||
                        (PortablePoint)_cpu.PortableWord(CompilationConstants.PointWord) != PortablePoint.Complete)
                        throw new InvalidOperationException();
                    break;
                }
                if (_invalidatePending)
                {
                    _runtime!.Invalidate(CompilationConstants.GuestMemorySpace, 0, CompilationConstants.GuestAddressSpan);
                    _invalidatePending = false;
                }
            }
            finally
            {
                _cpu.PortableWord(CompilationConstants.PointWord) = (uint)PortablePoint.None;
                GC.KeepAlive(this);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException();
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_code);
                _code = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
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

    }
}
