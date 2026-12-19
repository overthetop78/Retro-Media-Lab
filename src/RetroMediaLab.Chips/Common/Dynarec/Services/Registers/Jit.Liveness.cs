namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static LiveValue?[] AnalyzeLiveness(IrBlock block)
    {
        var uses = new List<int>?[block.Types.Length];
        var definitions = new int[block.Types.Length];
        Array.Fill(definitions, AllocationConstants.NoPosition);
        var constants = new bool[block.Types.Length];
        var low = new ulong[block.Types.Length];
        var high = new ulong[block.Types.Length];
        Span<Value> scratch = stackalloc Value[IrConstants.MaximumInlineOperands];

        for (int position = 0; position < block.Instructions.Length; position++)
        {
            Instruction node = block.Instructions[position];
            foreach (Value value in Inputs(block, node, scratch))
                Use(value, position);
            if (node.Result.IsNone)
                continue;
            int id = node.Result.Id;
            definitions[id] = position;
            if (node.Op == IrOp.Constant)
            {
                constants[id] = true;
                low[id] = node.Immediate;
                high[id] = node.High;
            }
        }

        int terminalPosition = block.Instructions.Length;
        Use(block.Terminal.Condition, terminalPosition);
        UseDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone)
            UseDestination(block.Terminal.NotTaken);

        var result = new LiveValue?[block.Types.Length];
        for (int id = 0; id < result.Length; id++)
        {
            if (definitions[id] == AllocationConstants.NoPosition)
                continue;
            result[id] = new LiveValue(
                new Value(id, block.Types[id]), definitions[id],
                uses[id]?.ToArray() ?? [], constants[id], low[id], high[id]);
        }
        return result;

        void Use(Value value, int position)
        {
            if (value.IsNone)
                return;
            List<int> positions = uses[value.Id] ??= [];
            if (positions.Count == 0 || positions[^1] != position)
                positions.Add(position);
        }

        void UseDestination(Destination destination)
        {
            Use(destination.Pc, terminalPosition);
            Use(destination.Mode, terminalPosition);
            Use(destination.Variant, terminalPosition);
        }
    }
}
