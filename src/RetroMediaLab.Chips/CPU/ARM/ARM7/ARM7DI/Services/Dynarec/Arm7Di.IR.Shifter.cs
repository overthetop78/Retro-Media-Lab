using System.Numerics;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly record struct Shifted(J.Value Value, J.Value Carry);
        private Shifted ShiftImmediate(J.Value operand, int type, int count, J.Value oldCarry)
        {
            if (count == 0)
            {
                J.Value sign = NonZero(And(operand, N.Negative));
                return type switch
                {
                    0 => new(operand, oldCarry),
                    1 => new(U(0), sign),
                    2 => new(_b.Choose(sign, U(uint.MaxValue), U(0)), sign),
                    _ => new(Or(ShiftRight(operand, U(1)), ShiftLeft(oldCarry, U(31))), And(operand, 1))
                };
            }
            J.Value carry = And(ShiftRight(operand, U((uint)(type == 0 ? 32 - count : count - 1))), 1);
            J.Value result = type switch
            {
                0 => ShiftLeft(operand, U((uint)count)),
                1 => ShiftRight(operand, U((uint)count)),
                2 => ShiftArithmetic(operand, U((uint)count)),
                _ => RotateRight(operand, U((uint)count))
            };
            return new(result, carry);
        }
        private Shifted ShiftRegister(J.Value operand, int type, J.Value inputCount, J.Value oldCarry)
        {
            J.Value count = And(inputCount, byte.MaxValue);
            J.Value zero = Equal(count, 0);
            J.Value small = Binary(J.IrOp.LessUnsigned, count, U(32));
            J.Value sign = NonZero(And(operand, N.Negative));
            J.Value ordinary = type switch
            {
                0 => ShiftLeft(operand, count),
                1 => ShiftRight(operand, count),
                2 => ShiftArithmetic(operand, count),
                _ => RotateRight(operand, count)
            };
            J.Value ordinaryCarry = And(ShiftRight(operand,
                type == 0 ? Sub(U(32), count) : Sub(count, U(1))), 1);
            J.Value large = type switch
            {
                0 or 1 => U(0),
                2 => _b.Choose(sign, U(uint.MaxValue), U(0)),
                _ => ordinary
            };
            J.Value largeCarry = type switch
            {
                0 => Binary(J.IrOp.And, Equal(count, 32), And(operand, 1)),
                1 => Binary(J.IrOp.And, Equal(count, 32), sign),
                2 => sign,
                _ => NonZero(And(ordinary, N.Negative))
            };
            return new(_b.Choose(zero, operand, _b.Choose(small, ordinary, large)),
                _b.Choose(zero, oldCarry, _b.Choose(small, ordinaryCarry, largeCarry)));
        }
        private Shifted ImmediateOperand()
        {
            int rotate = (int)((_opcode >> 8) & 15) * 2;
            uint value = BitOperations.RotateRight(_opcode & byte.MaxValue, rotate);
            return new(U(value), rotate == 0 ? CarryIn : U(value >> 31));
        }
    }
}
