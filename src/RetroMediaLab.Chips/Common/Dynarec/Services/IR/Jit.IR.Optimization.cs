using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock Optimize(IrBlock input, bool forwardGuestState = true)
    {
        Verify(input);
        return OptimizeVerified(input, forwardGuestState);
    }

    private static IrBlock OptimizeVerified(IrBlock input, bool forwardGuestState)
    {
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
        if (!ReferenceEquals(input, block))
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

internal static partial class Jit
{
    internal static IrBlock RemoveIdentities(IrBlock block)
    {
        bool hasCopy = false;
        foreach (Instruction node in block.Instructions)
        {
            if (node.Op != IrOp.Copy)
                continue;
            hasCopy = true;
            break;
        }
        if (!hasCopy)
            return block;

        var representatives = new Value[block.Types.Length];
        for (int id = 0; id < representatives.Length; id++)
            representatives[id] = new Value(id, block.Types[id]);

        var instructions = new List<Instruction>(block.Instructions.Length);
        var calls = new List<CallSite>(block.Calls.Length);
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
                Value[]? arguments = null;
                ReadOnlySpan<Value> originalArguments = oldCall.Arguments;
                for (int index = 0; index < originalArguments.Length; index++)
                {
                    Value old = originalArguments[index];
                    Value resolved = Resolve(old);
                    if (old == resolved)
                        continue;
                    arguments ??= originalArguments.ToArray();
                    arguments[index] = resolved;
                    changed = true;
                }
                node = node with { Auxiliary = calls.Count };
                calls.Add(arguments is null ? oldCall
                    : new CallSite(oldCall.Helper, arguments, oldCall.StateEffects));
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

internal static partial class Jit
{
    internal static IrBlock FoldConstants(IrBlock block)
    {
        var known = new bool[block.Types.Length];
        var low = new ulong[block.Types.Length];
        var high = new ulong[block.Types.Length];
        Instruction[]? instructions = null;

        for (int index = 0; index < block.Instructions.Length; index++)
        {
            Instruction node = block.Instructions[index];
            if (node.Result.IsNone)
                continue;

            if (node.Op == IrOp.Constant)
            {
                Remember(node.Result, node.Immediate, node.High);
                continue;
            }

            if (node.Op == IrOp.Select && IsKnown(node.A))
            {
                Value selected = low[node.A.Id] != 0 ? node.B : node.C;
                node = new Instruction(IrOp.Copy, node.Result, selected, Value.None, Value.None);
                instructions ??= (Instruction[])block.Instructions.Clone();
                instructions[index] = node;
            }

            if (!TryEvaluate(node, out ulong value, out ulong upper))
                continue;

            if (Bytes(node.Result.Type) == sizeof(uint))
                value = unchecked((uint)value);
            if (node.Result.Type != IrType.V128)
                upper = 0;

            instructions ??= (Instruction[])block.Instructions.Clone();
            instructions[index] = new Instruction(
                IrOp.Constant, node.Result, Value.None, Value.None, Value.None,
                value, upper);
            Remember(node.Result, value, upper);
        }

        return instructions is null ? block : new IrBlock(
            block.Key, block.StateBytes, instructions, block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);

        bool IsKnown(Value value) => !value.IsNone && known[value.Id];

        void Remember(Value result, ulong value, ulong upper)
        {
            known[result.Id] = true;
            low[result.Id] = value;
            high[result.Id] = upper;
        }

        bool TryEvaluate(Instruction node, out ulong value, out ulong upper)
        {
            value = upper = 0;
            if (!IsKnown(node.A))
                return false;
            ulong a = low[node.A.Id];
            ulong ah = high[node.A.Id];

            switch (node.Op)
            {
                case IrOp.Copy:
                case IrOp.Bitcast:
                    value = a;
                    upper = ah;
                    return true;
                case IrOp.ZeroExtend:
                    value = unchecked((uint)a);
                    return true;
                case IrOp.SignExtend:
                    value = unchecked((ulong)(long)(int)a);
                    return true;
                case IrOp.Truncate:
                    value = unchecked((uint)a);
                    return true;
                case IrOp.Not:
                    value = ~a;
                    return true;
                case IrOp.Negate:
                    value = unchecked(0UL - a);
                    return true;
            }

            if (!IsKnown(node.B))
                return false;
            ulong b = low[node.B.Id];
            bool narrow = node.A.Type == IrType.I32;
            int shift = unchecked((int)b);
            switch (node.Op)
            {
                case IrOp.Add: value = unchecked(a + b); break;
                case IrOp.Subtract: value = unchecked(a - b); break;
                case IrOp.Multiply: value = unchecked(a * b); break;
                case IrOp.DivideUnsigned32:
                    value = (uint)b == 0 ? 0u : (uint)a / (uint)b;
                    break;
                case IrOp.DivideSigned32:
                {
                    int dividend = unchecked((int)a);
                    int divisor = unchecked((int)b);
                    value = divisor == 0 ? 0u
                        : dividend == int.MinValue && divisor == -1 ? unchecked((uint)int.MinValue)
                        : unchecked((uint)(dividend / divisor));
                    break;
                }
                case IrOp.And: value = a & b; break;
                case IrOp.Or: value = a | b; break;
                case IrOp.Xor: value = a ^ b; break;
                case IrOp.Equal: value = a == b ? 1UL : 0UL; break;
                case IrOp.LessUnsigned: value = a < b ? 1UL : 0UL; break;
                case IrOp.LessSigned:
                    value = (narrow
                        ? unchecked((int)a) < unchecked((int)b)
                        : unchecked((long)a) < unchecked((long)b)) ? 1UL : 0UL;
                    break;
                case IrOp.ShiftLeft:
                    value = narrow ? unchecked((uint)a << shift) : a << shift;
                    break;
                case IrOp.ShiftRight:
                    value = narrow ? unchecked((uint)a >> shift) : a >> shift;
                    break;
                case IrOp.ShiftArithmetic:
                    value = narrow
                        ? unchecked((uint)((int)a >> shift))
                        : unchecked((ulong)((long)a >> shift));
                    break;
                case IrOp.RotateRight:
                    value = narrow
                        ? BitOperations.RotateRight(unchecked((uint)a), shift)
                        : BitOperations.RotateRight(a, shift);
                    break;
                case IrOp.VectorAnd:
                    value = a & b;
                    upper = ah & high[node.B.Id];
                    break;
                case IrOp.VectorOr:
                    value = a | b;
                    upper = ah | high[node.B.Id];
                    break;
                case IrOp.VectorXor:
                    value = a ^ b;
                    upper = ah ^ high[node.B.Id];
                    break;
                default:
                    return false;
            }
            return true;
        }
    }
}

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
