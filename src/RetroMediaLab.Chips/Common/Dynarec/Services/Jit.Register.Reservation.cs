namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class RegisterAllocator
    {
        private bool Reserve(Value value, int position, out Location location)
        {
            bool vector = value.Type is IrType.F32 or IrType.F64 or IrType.V128;
            int[] pool = vector ? _vectors : _general;
            int[] owners = vector ? _vectorOwners : _generalOwners;
            int required = !vector && value.Type == IrType.I64 &&
                _target.Architecture == Native.Architecture.X86 ? 2 : 1;

            int possible = 0;
            foreach (int register in pool)
            {
                int owner = owners[register];
                if (owner == AllocationConstants.NoRegister || !_protected.Contains(owner))
                    possible++;
            }
            if (possible < required)
            {
                location = default;
                return false;
            }

            while (CountFree(pool, owners) < required)
            {
                int victim = AllocationConstants.NoRegister;
                int latestUse = AllocationConstants.NoPosition;
                foreach (int id in _active)
                {
                    Location current = Current(id);
                    if (current.IsVector != vector || _protected.Contains(id))
                        continue;
                    int next = Live(id).NextUse(position);
                    if (victim == AllocationConstants.NoRegister || next > latestUse)
                    {
                        victim = id;
                        latestUse = next;
                    }
                }
                if (victim == AllocationConstants.NoRegister)
                    throw new InvalidOperationException(IrErrors.Allocation);
                Evict(victim);
            }

            int first = AllocationConstants.NoRegister;
            int second = AllocationConstants.NoRegister;
            // Reserve caller-saved registers for short-lived values. Values that
            // cross an actual native callback prefer the ABI's preserved registers.
            int callPosition = Live(value.Id).Definition == position ? position + 1 : position;
            bool crossesCall = _nextNativeCall[callPosition] < Live(value.Id).LastUse;
            for (int pass = 0; pass < 2; pass++)
            {
                bool preferPreserved = pass == 0 ? crossesCall : !crossesCall;
                foreach (int register in pool)
                {
                    if (owners[register] != AllocationConstants.NoRegister)
                        continue;
                    bool preserved = vector
                        ? ((_target.Abi.PreservedVectors >> register) & 1UL) != 0 &&
                            _target.Abi.PreservedVectorBits >= Bytes(value.Type) * 8
                        : ((_target.Abi.PreservedRegisters >> register) & 1UL) != 0;
                    if (preserved != preferPreserved)
                        continue;
                    if (first == AllocationConstants.NoRegister)
                        first = register;
                    else
                        second = register;
                    if (required == 1 || second != AllocationConstants.NoRegister)
                        break;
                }
                if (first != AllocationConstants.NoRegister &&
                    (required == 1 || second != AllocationConstants.NoRegister))
                    break;
            }

            owners[first] = value.Id;
            if (required == 2)
                owners[second] = value.Id;
            location = new Location(LocationKind.Register, value.Type, value.Id,
                first, required == 2 ? second : AllocationConstants.NoRegister);
            _locations[value.Id] = location;
            _active.Add(value.Id);
            return true;
        }

        private void Evict(int id)
        {
            Location old = Current(id);
            if (old.Kind != LocationKind.Register)
                throw new InvalidOperationException(IrErrors.Allocation);
            if (!_homeValid[id])
            {
                _before.Add(new RegisterTransfer(TransferKind.Save, old));
                _homeValid[id] = true;
            }
            Release(id);
        }

        private static int CountFree(int[] pool, int[] owners)
        {
            int count = 0;
            foreach (int register in pool)
            {
                if (owners[register] == AllocationConstants.NoRegister)
                    count++;
            }
            return count;
        }
    }
}
