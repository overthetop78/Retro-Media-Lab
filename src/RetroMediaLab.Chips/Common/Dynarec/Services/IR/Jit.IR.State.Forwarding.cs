namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    private readonly record struct StateValue(
        int Offset, IrType Type, Value Value, int StoreIndex)
    {
        internal int End => checked(Offset + Bytes(Type));
    }

    internal static IrBlock ForwardState(IrBlock block)
    {
        var values = new List<StateValue>();
        bool[]? removed = null;
        int removedCount = 0;
        Instruction[]? rewritten = null;

        for (int index = 0; index < block.Instructions.Length; index++)
        {
            Instruction node = block.Instructions[index];
            if (node.Op == IrOp.Call)
            {
                HelperStateEffects effects = block.Calls[node.Auxiliary].StateEffects;
                if ((effects & HelperStateEffects.Write) == 0)
                {
                    // A read-only helper observes stores but cannot invalidate values.
                    // A state-independent helper neither observes nor changes them.
                    if ((effects & HelperStateEffects.Read) != 0)
                    {
                        for (int slot = 0; slot < values.Count; slot++)
                            values[slot] = values[slot] with { StoreIndex = -1 };
                    }
                    continue;
                }
            }
            if (node.IsBarrier || node.Op is IrOp.Checkpoint or IrOp.Guard)
            {
                values.Clear();
                continue;
            }

            if (node.Op == IrOp.LoadState)
            {
                int end = checked(node.Offset + Bytes(node.Result.Type));
                int exact = -1;
                for (int slot = 0; slot < values.Count; slot++)
                {
                    StateValue candidate = values[slot];
                    if (candidate.Offset == node.Offset && candidate.Type == node.Result.Type)
                    {
                        exact = slot;
                        break;
                    }
                }
                if (exact >= 0)
                {
                    rewritten ??= (Instruction[])block.Instructions.Clone();
                    rewritten[index] = new Instruction(
                        IrOp.Copy, node.Result, values[exact].Value, Value.None, Value.None);
                    continue;
                }

                // This read remains a real load. It observes every overlapping store.
                for (int slot = 0; slot < values.Count; slot++)
                {
                    StateValue old = values[slot];
                    if (old.Offset < end && node.Offset < old.End)
                        values[slot] = old with { StoreIndex = -1 };
                }
                values.Add(new StateValue(node.Offset, node.Result.Type, node.Result, -1));
                continue;
            }

            if (node.Op != IrOp.StoreState)
                continue;

            int storeEnd = checked(node.Offset + Bytes(node.A.Type));
            for (int slot = values.Count - 1; slot >= 0; slot--)
            {
                StateValue old = values[slot];
                if (old.Offset >= storeEnd || node.Offset >= old.End)
                    continue;

                if (old.StoreIndex >= 0 && node.Offset <= old.Offset && storeEnd >= old.End)
                {
                    removed ??= new bool[block.Instructions.Length];
                    if (!removed[old.StoreIndex])
                    {
                        removed[old.StoreIndex] = true;
                        removedCount++;
                    }
                }
                values.RemoveAt(slot);
            }
            values.Add(new StateValue(node.Offset, node.A.Type, node.A, index));
        }

        if (rewritten is null && removed is null)
            return block;

        Instruction[] source = rewritten ?? block.Instructions;
        Instruction[] instructions = source;
        if (removed is not null)
        {
            instructions = new Instruction[source.Length - removedCount];
            int output = 0;
            for (int index = 0; index < source.Length; index++)
            {
                if (!removed[index])
                    instructions[output++] = source[index];
            }
        }
        return new IrBlock(
            block.Key, block.StateBytes, instructions, block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
    }
}
