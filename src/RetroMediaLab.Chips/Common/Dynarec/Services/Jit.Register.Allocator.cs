namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class RegisterAllocator
    {
        private readonly IrBlock _block;
        private readonly Native.Target _target;
        private readonly LiveValue?[] _live;
        private readonly int[] _nextNativeCall;
        private readonly Location?[] _locations;
        private readonly bool[] _homeValid;
        private readonly int[] _general;
        private readonly int[] _vectors;
        private readonly int[] _generalOwners = new int[RegisterPools.HardwareRegisterCount];
        private readonly int[] _vectorOwners = new int[RegisterPools.HardwareRegisterCount];
        private readonly List<int> _active = [];
        private readonly HashSet<int> _protected = [];
        private readonly List<RegisterTransfer> _before = [];
        private bool _built;

        internal RegisterAllocator(IrBlock block, Native.Target target)
        {
            Verify(block);
            _block = block;
            _target = target;
            _live = AnalyzeLiveness(block);
            _nextNativeCall = new int[block.Instructions.Length + 1];
            int nextCall = int.MaxValue;
            _nextNativeCall[^1] = nextCall;
            for (int position = block.Instructions.Length - 1; position >= 0; position--)
            {
                if (block.Instructions[position].Op is IrOp.Call or IrOp.ReadMemory or IrOp.WriteMemory)
                    nextCall = position;
                _nextNativeCall[position] = nextCall;
            }
            _locations = new Location?[block.Types.Length];
            _homeValid = new bool[block.Types.Length];
            _general = RegisterPools.General(target.Architecture);
            _vectors = RegisterPools.Vectors(target.Architecture,
                NeedsFmaScratch(block) ? RegisterPools.FmaScratchCount : RegisterPools.VectorScratchCount);
            Array.Fill(_generalOwners, AllocationConstants.NoRegister);
            Array.Fill(_vectorOwners, AllocationConstants.NoRegister);
        }

        internal RegisterPlan Build()
        {
            ObjectDisposedException.ThrowIf(_built, this);
            _built = true;
            var allocations = new InstructionAllocation[_block.Instructions.Length];
            int maxArguments = RegisterPools.MemoryHelperArguments;
            Span<Value> scratch = stackalloc Value[IrConstants.MaximumInlineOperands];
            for (int position = 0; position < allocations.Length; position++)
            {
                Instruction node = _block.Instructions[position];
                ReadOnlySpan<Value> inputs = Inputs(_block, node, scratch);
                ExpireBefore(position);
                _protected.Clear();
                _before.Clear();
                if (node.Op is IrOp.If or IrOp.EndIf)
                {
                    // Both paths meet with identical homes, never path-specific registers.
                    while (_active.Count != 0)
                        Evict(_active[^1]);
                }
                foreach (Value input in inputs)
                    _protected.Add(input.Id);

                var sourceLocations = new Location[inputs.Length];
                for (int index = 0; index < inputs.Length; index++)
                    sourceLocations[index] = Source(inputs[index], position);

                // No reload follows this release. The backend reads all sources before
                // committing the result, so their registers can host that result.
                foreach (Value input in inputs)
                {
                    if (Live(input.Id).LastUse == position)
                        Release(input.Id);
                }

                Location result = Destination(node, position);
                var across = new List<Location>();
                if (node.IsBarrier)
                {
                    foreach (int id in _active)
                    {
                        if (id != node.Result.Id && Live(id).LastUse > position)
                            across.Add(Current(id));
                    }
                }

                if (node.Op == IrOp.Call)
                    maxArguments = Math.Max(maxArguments, inputs.Length);
                allocations[position] = new InstructionAllocation(
                    sourceLocations, result, _before.ToArray(), across.ToArray());
            }

            var terminal = new List<Location>();
            if (!_block.Terminal.Condition.IsNone)
                terminal.Add(Current(_block.Terminal.Condition.Id));
            AddDestination(_block.Terminal.Taken);
            if (!_block.Terminal.Condition.IsNone)
                AddDestination(_block.Terminal.NotTaken);

            return new RegisterPlan(
                allocations,
                terminal.ToArray(),
                checked(_block.Types.Length * AllocationConstants.SlotBytes),
                maxArguments);

            void AddDestination(Destination destination)
            {
                terminal.Add(Current(destination.Pc.Id));
                terminal.Add(Current(destination.Mode.Id));
                terminal.Add(Current(destination.Variant.Id));
            }
        }

        private LiveValue Live(int id)
            => _live[id] ?? throw new ArgumentException(IrErrors.Definition);

        private Location Current(int id)
            => _locations[id] ?? throw new ArgumentException(IrErrors.Definition);

        private Location Source(Value value, int position)
        {
            Location old = Current(value.Id);
            if (old.Kind is LocationKind.Constant or LocationKind.Register)
                return old;
            if (!_homeValid[value.Id])
                throw new InvalidOperationException(IrErrors.Allocation);
            if (!Reserve(value, position, out Location location))
                return old;
            _before.Add(new RegisterTransfer(TransferKind.Reload, location));
            return location;
        }

        private Location Destination(Instruction node, int position)
        {
            if (node.Result.IsNone || Live(node.Result.Id).Uses.Length == 0)
                return new Location(LocationKind.Discard, node.Result.Type, node.Result.Id);

            Value value = node.Result;
            LiveValue live = Live(value.Id);
            if (live.IsConstant)
            {
                var constant = new Location(LocationKind.Constant, value.Type, value.Id,
                    Low: live.Low, High: live.High);
                _locations[value.Id] = constant;
                return constant;
            }

            if (Reserve(value, position, out Location register))
            {
                _homeValid[value.Id] = false;
                return register;
            }
            var home = new Location(LocationKind.Home, value.Type, value.Id);
            _locations[value.Id] = home;
            _homeValid[value.Id] = true;
            return home;
        }

        private void ExpireBefore(int position)
        {
            for (int index = _active.Count - 1; index >= 0; index--)
            {
                int id = _active[index];
                if (Live(id).LastUse < position)
                    Release(id);
            }
        }

        private void Release(int id)
        {
            Location? optional = _locations[id];
            if (optional is not Location location || location.Kind != LocationKind.Register)
                return;
            int[] owners = location.IsVector ? _vectorOwners : _generalOwners;
            owners[location.Register] = AllocationConstants.NoRegister;
            if (location.HighRegister != AllocationConstants.NoRegister)
                owners[location.HighRegister] = AllocationConstants.NoRegister;
            _active.Remove(id);
            _locations[id] = new Location(LocationKind.Home, location.Type, id);
        }
        private static bool NeedsFmaScratch(IrBlock block)
        {
            foreach (Instruction instruction in block.Instructions)
                if (instruction.Op == IrOp.FloatFusedMultiplyAdd) return true;
            return false;
        }
    }
}
