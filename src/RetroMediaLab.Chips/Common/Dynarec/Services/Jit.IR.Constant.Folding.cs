using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock FoldConstants(IrBlock block)
    {
        var known = new bool[block.Types.Length];
        var low = new ulong[block.Types.Length];
        var high = new ulong[block.Types.Length];
        var instructions = (Instruction[])block.Instructions.Clone();
        bool changed = false;

        for (int index = 0; index < instructions.Length; index++)
        {
            Instruction node = instructions[index];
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
                instructions[index] = node;
                changed = true;
            }

            if (!TryEvaluate(node, out ulong value, out ulong upper))
                continue;

            if (Bytes(node.Result.Type) == sizeof(uint))
                value = unchecked((uint)value);
            if (node.Result.Type != IrType.V128)
                upper = 0;

            instructions[index] = new Instruction(
                IrOp.Constant, node.Result, Value.None, Value.None, Value.None,
                value, upper);
            Remember(node.Result, value, upper);
            changed = true;
        }

        return !changed ? block : new IrBlock(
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
