using System.Numerics;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly record struct Shifted(Dynarec.Value Value, Dynarec.Value Carry);
        private Shifted ShiftImmediate(Dynarec.Value operand, int type, int count, Dynarec.Value oldCarry)
        {
            if (count == 0)
            {
                Dynarec.Value sign = NonZero(And(operand, Arm7DiCompilationConstants.Negative));
                return type switch
                {
                    0 => new(operand, oldCarry),
                    1 => new(U(0), sign),
                    2 => new(Choose(sign, U(uint.MaxValue), U(0)), sign),
                    _ => new(Or(ShiftRight(operand, U(1)), ShiftLeft(oldCarry, U(31))), And(operand, 1))
                };
            }
            Dynarec.Value carry = And(ShiftRight(operand, U((uint)(type == 0 ? 32 - count : count - 1))), 1);
            Dynarec.Value result = type switch
            {
                0 => ShiftLeft(operand, U((uint)count)),
                1 => ShiftRight(operand, U((uint)count)),
                2 => ShiftArithmetic(operand, U((uint)count)),
                _ => RotateRight(operand, U((uint)count))
            };
            return new(result, carry);
        }
        private Shifted ShiftRegister(Dynarec.Value operand, int type, Dynarec.Value inputCount, Dynarec.Value oldCarry)
        {
            Dynarec.Value count = And(inputCount, byte.MaxValue);
            Dynarec.Value zero = Equal(count, 0);
            Dynarec.Value small = Binary(Dynarec.IrOp.LessUnsigned, count, U(32));
            Dynarec.Value sign = NonZero(And(operand, Arm7DiCompilationConstants.Negative));
            Dynarec.Value ordinary = type switch
            {
                0 => ShiftLeft(operand, count),
                1 => ShiftRight(operand, count),
                2 => ShiftArithmetic(operand, count),
                _ => RotateRight(operand, count)
            };
            Dynarec.Value ordinaryCarry = And(ShiftRight(operand,
                type == 0 ? Sub(U(32), count) : Sub(count, U(1))), 1);
            Dynarec.Value large = type switch
            {
                0 or 1 => U(0),
                2 => Choose(sign, U(uint.MaxValue), U(0)),
                _ => ordinary
            };
            Dynarec.Value largeCarry = type switch
            {
                0 => Binary(Dynarec.IrOp.And, Equal(count, 32), And(operand, 1)),
                1 => Binary(Dynarec.IrOp.And, Equal(count, 32), sign),
                2 => sign,
                _ => NonZero(And(ordinary, Arm7DiCompilationConstants.Negative))
            };
            return new(Choose(zero, operand, Choose(small, ordinary, large)),
                Choose(zero, oldCarry, Choose(small, ordinaryCarry, largeCarry)));
        }
        private Shifted ImmediateOperand()
        {
            int rotate = (int)((_opcode >> 8) & 15) * 2;
            uint value = BitOperations.RotateRight(_opcode & byte.MaxValue, rotate);
            return new(U(value), rotate == 0 ? CarryIn : U(value >> 31));
        }
    }
}
