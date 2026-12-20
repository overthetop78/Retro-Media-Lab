using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private void Alu(uint instruction)
        {
            uint operation = instruction >> DspAluShift;
            if (operation > DspAluRotateByte) return;
            Dynarec.Value accumulator = Get(DspSlot.AC);
            if (operation == DspAluNop)
            {
                Set(DspSlot.ALU, And(accumulator, DspValueMask));
                return;
            }
            if (operation is not (DspAluAnd or DspAluOr or DspAluXor or DspAluAdd or DspAluSubtract or
                DspAluAdd48 or DspAluShiftRight or DspAluRotateRight or DspAluShiftLeft or DspAluRotateLeft or DspAluRotateByte))
                return;
            bool wide = operation == DspAluAdd48;
            bool arithmetic = operation is DspAluAdd or DspAluSubtract or DspAluAdd48;
            Dynarec.Value left = And(accumulator, wide ? DspValueMask : uint.MaxValue);
            Dynarec.Value right = And(Get(DspSlot.P), wide ? DspValueMask : uint.MaxValue);
            Dynarec.Value result = operation switch
            {
                DspAluAnd => B(Dynarec.IrOp.And, left, right),
                DspAluOr => Or(left, right),
                DspAluXor => Xor(left, right),
                DspAluAdd or DspAluAdd48 => Add(left, right),
                DspAluSubtract => Sub(left, right),
                DspAluShiftRight => Or(Shr(left, 1), And(left, DspLowSignMask)),
                DspAluRotateRight => RotateLeft32(left, DspRotateBitShift),
                DspAluShiftLeft => Shl(left, 1),
                DspAluRotateLeft => RotateLeft32(left, 1),
                _ => RotateLeft32(left, DspRotateByteShift)
            };
            Dynarec.Value carry = operation switch
            {
                DspAluAdd => Bit(result, DspCarry32Shift),
                DspAluAdd48 => Bit(result, DspCarry48Shift),
                DspAluSubtract => Compare(Dynarec.IrOp.LessUnsigned, left, right),
                DspAluShiftRight or DspAluRotateRight => And(left, 1),
                DspAluShiftLeft or DspAluRotateLeft => Bit(left, DspRotateBitShift),
                DspAluRotateByte => Bit(left, DspRotateByteCarryShift),
                _ => K(0)
            };
            result = And(result, wide ? DspValueMask : uint.MaxValue);
            Dynarec.Value flags = Or(Shl(carry, DspCarryFlagShift),
                Or(Shl(Equal(result, 0), DspZeroFlagShift),
                    Shl(Bit(result, wide ? DspSign48Shift : DspRotateBitShift), DspSignFlagShift)));
            if (arithmetic)
            {
                Dynarec.Value signs = Xor(left, right);
                if (operation != DspAluSubtract) signs = Xor(signs, K(-1));
                Dynarec.Value overflow = Bit(B(Dynarec.IrOp.And, signs, Xor(left, result)), wide ? DspSign48Shift : DspRotateBitShift);
                flags = Or(flags, Shl(overflow, DspOverflowFlagShift));
            }
            long mask = arithmetic ? DspArithmeticFlagsMask : DspLogicFlagsMask;
            Set(DspSlot.Control, Or(And(Get(DspSlot.Control), ~mask), And(flags, mask)));
            Set(DspSlot.ALU, wide ? result : Or(And(accumulator, DspUpperMask), result));
        }
    }
}
