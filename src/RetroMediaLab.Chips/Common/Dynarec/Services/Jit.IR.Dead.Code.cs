namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock EliminateDeadCode(IrBlock block)
    {
        var live = new bool[block.Types.Length];
        var keep = new bool[block.Instructions.Length];
        Mark(block.Terminal.Condition);
        MarkDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone)
            MarkDestination(block.Terminal.NotTaken);

        int retained = 0;
        Span<Value> scratch = stackalloc Value[IrConstants.MaximumInlineOperands];
        for (int index = block.Instructions.Length - 1; index >= 0; index--)
        {
            Instruction node = block.Instructions[index];
            bool used = node.Result.Id >= 0 && live[node.Result.Id];
            if (!used && !HasEffects(block, node))
                continue;

            keep[index] = true;
            retained++;
            foreach (Value input in Inputs(block, node, scratch))
                Mark(input);
        }

        if (retained == block.Instructions.Length)
            return block;

        var instructions = new Instruction[retained];
        int output = 0;
        for (int index = 0; index < keep.Length; index++)
        {
            if (keep[index])
                instructions[output++] = block.Instructions[index];
        }

        // Value identities stay stable. Unused type entries require no native register.
        return new IrBlock(
            block.Key,
            block.StateBytes,
            instructions,
            block.Types,
            block.Accesses,
            block.Calls,
            block.Dependencies,
            block.GuestSnapshot,
            block.Terminal,
            block.FloatingStatusObservable);

        void Mark(Value value)
        {
            if (value.Id >= 0)
                live[value.Id] = true;
        }

        void MarkDestination(Destination destination)
        {
            Mark(destination.Pc);
            Mark(destination.Mode);
            Mark(destination.Variant);
        }
    }
}
