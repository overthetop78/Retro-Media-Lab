namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private readonly record struct Fact(bool Known, ulong Low, ulong High);

        private static IrInstruction Constant(Value result, Fact fact)
            => new(IrOp.Constant, result, Value.None, Value.None, Value.None, fact.Low, fact.High);

        private static bool Fold(IrInstruction instruction, Fact[] facts, out Fact result)
        {
            result = default;
            if (instruction.Op == IrOp.Constant)
            {
                result = new(true, instruction.Immediate, instruction.High);
                return true;
            }
            Fact a = instruction.A.IsNone ? default : facts[instruction.A.Id];
            if (!a.Known) return false;
            if (instruction.Op == IrOp.Copy)
            {
                result = a;
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                Value selected = a.Low != 0 ? instruction.B : instruction.C;
                result = selected.IsNone ? default : facts[selected.Id];
                return result.Known;
            }
            int bits = IntegerBits(instruction.Result.Type);
            if (bits == 0) return false;
            ulong mask = Mask(bits);
            int inputBits = IntegerBits(instruction.A.Type);
            if (inputBits == 0) return false;
            ulong x = a.Low & Mask(inputBits);
            ulong value;
            switch (instruction.Op)
            {
                case IrOp.Not: value = ~x; break;
                case IrOp.Negate: value = unchecked(0UL - x); break;
                case IrOp.ZeroExtend:
                case IrOp.Truncate: value = x; break;
                case IrOp.SignExtend: value = unchecked((ulong)Signed(x, inputBits)); break;
                default:
                    Fact b = instruction.B.IsNone ? default : facts[instruction.B.Id];
                    if (!b.Known) return false;
                    ulong y = b.Low & Mask(IntegerBits(instruction.B.Type));
                    int count = (int)(y & (uint)(inputBits - 1));
                    switch (instruction.Op)
                    {
                        case IrOp.Add: value = unchecked(x + y); break;
                        case IrOp.Subtract: value = unchecked(x - y); break;
                        case IrOp.Multiply: value = unchecked(x * y); break;
                        case IrOp.And: value = x & y; break;
                        case IrOp.Or: value = x | y; break;
                        case IrOp.Xor: value = x ^ y; break;
                        case IrOp.ShiftLeft: value = x << count; break;
                        case IrOp.ShiftRight: value = x >> count; break;
                        case IrOp.ShiftArithmetic: value = unchecked((ulong)(Signed(x, inputBits) >> count)); break;
                        case IrOp.RotateRight:
                            value = count == 0 ? x : (x >> count) | (x << (inputBits - count));
                            break;
                        case IrOp.Equal: value = x == y ? 1UL : 0; break;
                        case IrOp.LessUnsigned: value = x < y ? 1UL : 0; break;
                        case IrOp.LessSigned: value = Signed(x, inputBits) < Signed(y, inputBits) ? 1UL : 0; break;
                        default: return false;
                    }
                    break;
            }
            result = new(true, value & mask, 0);
            return true;
        }

        private static int IntegerBits(DataType type) => type switch
        {
            DataType.I8 => sizeof(byte) * Limits.ByteBits,
            DataType.I16 => sizeof(ushort) * Limits.ByteBits,
            DataType.I32 => sizeof(uint) * Limits.ByteBits,
            DataType.I64 => sizeof(ulong) * Limits.ByteBits,
            _ => 0
        };
        private static ulong Mask(int bits)
            => bits == Limits.AddressBits ? ulong.MaxValue : (1UL << bits) - 1;
        private static long Signed(ulong value, int bits)
            => unchecked((long)(value << (Limits.AddressBits - bits))) >> (Limits.AddressBits - bits);
    }
}
