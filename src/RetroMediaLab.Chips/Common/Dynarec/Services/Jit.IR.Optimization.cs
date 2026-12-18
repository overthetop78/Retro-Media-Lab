namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock Optimize(IrBlock input, bool forwardGuestState = true)
    {
        Verify(input);
        IrBlock block = input;
        while (true)
        {
            IrBlock previous = block;
            block = RemoveIdentities(block);
            block = FoldConstants(block);
            if (forwardGuestState) block = ForwardState(block);
            block = SimplifyIntegers(block);
            block = RemoveIdentities(block);
            block = EliminateDeadCode(block);
            if (ReferenceEquals(previous, block)) break;
        }
        Verify(block);
        return block;
    }

    private static IrBlock SimplifyIntegers(IrBlock block)
    {
        var constants = new Dictionary<int, ulong>();
        Instruction[]? rewritten = null;
        for (int index = 0; index < block.Instructions.Length; index++)
        {
            Instruction node = block.Instructions[index];
            if (node.Op == IrOp.Constant)
            {
                if (Integer(node.Result.Type))
                    constants.Add(node.Result.Id, node.Immediate);
                continue;
            }
            if (node.Result.IsNone || !Integer(node.Result.Type))
                continue;

            bool aKnown = constants.TryGetValue(node.A.Id, out ulong a);
            bool bKnown = constants.TryGetValue(node.B.Id, out ulong b);
            Instruction replacement = node;
            switch (node.Op)
            {
                case IrOp.Select when node.B == node.C:
                    replacement = Copy(node, node.B);
                    break;
                case IrOp.Add:
                case IrOp.Or:
                case IrOp.Xor:
                    if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    else if (aKnown && a == 0)
                        replacement = Copy(node, node.B);
                    else if (node.Op == IrOp.Xor && node.A == node.B)
                        replacement = Zero(node);
                    break;
                case IrOp.Subtract:
                    if (node.A == node.B)
                        replacement = Zero(node);
                    else if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.Multiply:
                    if ((aKnown && a == 0) || (bKnown && b == 0))
                        replacement = Zero(node);
                    else if (aKnown && a == 1)
                        replacement = Copy(node, node.B);
                    else if (bKnown && b == 1)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.And:
                    if ((aKnown && a == 0) || (bKnown && b == 0))
                        replacement = Zero(node);
                    else if (node.A == node.B)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.Equal when node.A == node.B:
                    replacement = new Instruction(
                        IrOp.Constant, node.Result, Value.None, Value.None, Value.None, 1);
                    break;
                case IrOp.LessSigned when node.A == node.B:
                case IrOp.LessUnsigned when node.A == node.B:
                    replacement = Zero(node);
                    break;
            }

            if (replacement == node)
                continue;
            rewritten ??= (Instruction[])block.Instructions.Clone();
            rewritten[index] = replacement;
            if (replacement.Op == IrOp.Constant)
                constants.Add(replacement.Result.Id, replacement.Immediate);
        }

        return rewritten is null ? block : new IrBlock(
            block.Key, block.StateBytes, rewritten, block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);

        static Instruction Copy(Instruction node, Value source)
            => new(IrOp.Copy, node.Result, source, Value.None, Value.None);

        static Instruction Zero(Instruction node)
            => new(IrOp.Constant, node.Result, Value.None, Value.None, Value.None);
    }
}
