namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock RemoveIdentities(IrBlock block)
    {
        var representatives = new Value[block.Types.Length];
        for (int id = 0; id < representatives.Length; id++)
            representatives[id] = new Value(id, block.Types[id]);

        var instructions = new List<Instruction>(block.Instructions.Length);
        var calls = new List<CallSite>();
        bool changed = false;
        foreach (Instruction original in block.Instructions)
        {
            Instruction node = original with
            {
                A = Resolve(original.A),
                B = Resolve(original.B),
                C = Resolve(original.C)
            };

            if (node.Op == IrOp.Copy)
            {
                representatives[node.Result.Id] = node.A;
                changed = true;
                continue;
            }

            if (node.Op == IrOp.Guard)
            {
                Value variant = Resolve(original.GuardVariant);
                changed |= variant != original.GuardVariant;
                node = node with { Auxiliary = variant.Id };
            }

            if (node.Op == IrOp.Call)
            {
                CallSite oldCall = block.Calls[node.Auxiliary];
                var arguments = new Value[oldCall.Arguments.Length];
                for (int index = 0; index < arguments.Length; index++)
                {
                    Value old = oldCall.Arguments[index];
                    arguments[index] = Resolve(old);
                    changed |= old != arguments[index];
                }
                node = node with { Auxiliary = calls.Count };
                calls.Add(new CallSite(oldCall.Helper, arguments, oldCall.StateEffects));
            }

            changed |= node.A != original.A || node.B != original.B || node.C != original.C;
            instructions.Add(node);
        }

        if (!changed)
            return block;

        Terminal oldTerminal = block.Terminal;
        var terminal = oldTerminal with
        {
            Condition = Resolve(oldTerminal.Condition),
            Taken = ResolveDestination(oldTerminal.Taken),
            NotTaken = oldTerminal.Condition.IsNone
                ? oldTerminal.NotTaken
                : ResolveDestination(oldTerminal.NotTaken)
        };
        return new IrBlock(
            block.Key,
            block.StateBytes,
            instructions.ToArray(),
            block.Types,
            block.Accesses,
            calls.ToArray(),
            block.Dependencies,
            block.GuestSnapshot,
            terminal,
            block.FloatingStatusObservable);

        Value Resolve(Value value)
            => value.IsNone ? value : representatives[value.Id];

        Destination ResolveDestination(Destination destination)
            => new(
                Resolve(destination.Pc),
                Resolve(destination.Mode),
                Resolve(destination.Variant));
    }
}
