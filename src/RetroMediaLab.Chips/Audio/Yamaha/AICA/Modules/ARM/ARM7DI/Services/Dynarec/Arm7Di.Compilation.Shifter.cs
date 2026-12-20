using System.Numerics;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly record struct Shifted(JitApi.Value Value, JitApi.Value Carry);
        private Shifted ShiftImmediate(JitApi.Value operand, int type, int count, JitApi.Value oldCarry)
        {
            if (count == 0)
            {
                JitApi.Value sign = NonZero(And(operand, Arm7JitConstants.Negative));
                return type switch
                {
                    0 => new(operand, oldCarry),
                    1 => new(U(0), sign),
                    2 => new(_b.Choose(sign, U(uint.MaxValue), U(0)), sign),
                    _ => new(Or(ShiftRight(operand, U(1)), ShiftLeft(oldCarry, U(31))), And(operand, 1))
                };
            }
            JitApi.Value carry = And(ShiftRight(operand, U((uint)(type == 0 ? 32 - count : count - 1))), 1);
            JitApi.Value result = type switch
            {
                0 => ShiftLeft(operand, U((uint)count)),
                1 => ShiftRight(operand, U((uint)count)),
                2 => ShiftArithmetic(operand, U((uint)count)),
                _ => RotateRight(operand, U((uint)count))
            };
            return new(result, carry);
        }
        private Shifted ShiftRegister(JitApi.Value operand, int type, JitApi.Value inputCount, JitApi.Value oldCarry)
        {
            JitApi.Value count = And(inputCount, byte.MaxValue);
            JitApi.Value zero = Equal(count, 0);
            JitApi.Value small = Binary(JitApi.IrOp.LessUnsigned, count, U(32));
            JitApi.Value sign = NonZero(And(operand, Arm7JitConstants.Negative));
            JitApi.Value ordinary = type switch
            {
                0 => ShiftLeft(operand, count),
                1 => ShiftRight(operand, count),
                2 => ShiftArithmetic(operand, count),
                _ => RotateRight(operand, count)
            };
            JitApi.Value ordinaryCarry = And(ShiftRight(operand,
                type == 0 ? Sub(U(32), count) : Sub(count, U(1))), 1);
            JitApi.Value large = type switch
            {
                0 or 1 => U(0),
                2 => _b.Choose(sign, U(uint.MaxValue), U(0)),
                _ => ordinary
            };
            JitApi.Value largeCarry = type switch
            {
                0 => Binary(JitApi.IrOp.And, Equal(count, 32), And(operand, 1)),
                1 => Binary(JitApi.IrOp.And, Equal(count, 32), sign),
                2 => sign,
                _ => NonZero(And(ordinary, Arm7JitConstants.Negative))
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
