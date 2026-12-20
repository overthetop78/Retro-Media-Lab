using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value Wide(Dynarec.Value value, bool signed = false)
            => EmitUnary(signed ? Dynarec.IrOp.SignExtend : Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
        private Dynarec.Value Low32(Dynarec.Value value) => EmitUnary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
        private Dynarec.Value High32(Dynarec.Value value)
            => Low32(EmitBinary(Dynarec.IrOp.ShiftRight, value, U(Arm7DiCompilationConstants.RegisterBits), Dynarec.DataType.I64));
        private Shifted DataOperand()
        {
            if ((_opcode & (1u << 25)) != 0) return ImmediateOperand();
            int type = (int)((_opcode >> 5) & 3);
            int rm = (int)(_opcode & 15);
            if ((_opcode & (1u << 4)) == 0)
                return ShiftImmediate(Register(rm), type, (int)((_opcode >> 7) & 31), CarryIn);
            Charge(1);
            Dynarec.Value count = And(Register((int)((_opcode >> 8) & 15)), byte.MaxValue);
            Register(15, Add(Register(15), U(sizeof(uint))));
            return ShiftRegister(Register(rm), type, count, CarryIn);
        }
        private void FinishDataPc(bool restore)
        {
            if (restore)
            {
                Charge(1);
                Call(Arm7DiCompilationConstants.Helper.RestoreCpsr);
            }
            Register(15, And(Register(15), ~((uint)sizeof(uint) - 1)));
            Register(Arm7Register.R15_ARM_NEXT, Register(15));
            Register(15, Add(Register(15), U(sizeof(uint))));
        }
        private bool TryEmitData()
        {
            if ((_opcode & 0x0C000000) != 0) return false;
            bool immediate = (_opcode & (1u << 25)) != 0;
            if (!immediate && (_opcode & 0x90) == 0x90) return false;
            int operation = (int)((_opcode >> 21) & 15);
            bool flags = (_opcode & (1u << 20)) != 0;
            bool test = operation is >= 8 and <= 11;
            if (test && !flags) return false;
            int rd = (int)((_opcode >> 12) & 15), rn = (int)((_opcode >> 16) & 15);
            Shifted operand = DataOperand();
            Dynarec.Value left = Register(rn), right = operand.Value;
            Dynarec.Value result;
            Dynarec.Value carry = operand.Carry;
            Dynarec.Value overflow = U(0);
            bool arithmetic = operation is 2 or 3 or 4 or 5 or 6 or 7 or 10 or 11;
            if (arithmetic)
            {
                bool subtract = operation is 2 or 3 or 6 or 7 or 10;
                if (operation is 3 or 7) (left, right) = (right, left);
                Dynarec.Value extra = operation == 5 ? CarryIn : operation is 6 or 7 ? Sub(U(1), CarryIn) : U(0);
                Dynarec.Value first = Wide(left), second = EmitBinary(Dynarec.IrOp.Add, Wide(right), Wide(extra), Dynarec.DataType.I64);
                Dynarec.Value wide = EmitBinary(subtract ? Dynarec.IrOp.Subtract : Dynarec.IrOp.Add, first, second, Dynarec.DataType.I64);
                result = Low32(wide);
                carry = subtract
                    ? Equal(EmitBinary(Dynarec.IrOp.LessUnsigned, first, second, Dynarec.DataType.I32), 0)
                    : NonZero(High32(wide));
                Dynarec.Value signs = subtract ? Xor(left, right) : Not(Xor(left, right));
                overflow = NonZero(And(Binary(Dynarec.IrOp.And, signs, Xor(left, result)), Arm7DiCompilationConstants.Negative));
            }
            else result = operation switch
            {
                0 or 8 => Binary(Dynarec.IrOp.And, left, right),
                1 or 9 => Xor(left, right),
                12 => Or(left, right),
                13 => right,
                14 => Binary(Dynarec.IrOp.And, left, Not(right)),
                _ => Not(right)
            };
            if (!test) Register(rd, result);
            if (test || flags && rd != 15)
            {
                if (arithmetic) WriteArithmeticFlags(result, carry, overflow);
                else WriteLogicalFlags(result, carry);
            }
            if (rd == 15) FinishDataPc(flags);
            Complete();
            return true;
        }
        private Dynarec.Value MultiplyTicks(Dynarec.Value source, bool signed, bool accumulate)
        {
            Dynarec.Value magnitude = signed ? Choose(NonZero(And(source, Arm7DiCompilationConstants.Negative)), Not(source), source) : source;
            uint first = accumulate ? 3u : 2u;
            return Choose(Equal(And(magnitude, 0xFFFFFF00), 0), U(first),
                Choose(Equal(And(magnitude, 0xFFFF0000), 0), U(first + 1),
                    Choose(Equal(And(magnitude, 0xFF000000), 0), U(first + 2), U(first + 3))));
        }
        private bool TryEmitMultiply()
        {
            uint form = _opcode & 0x0F8000F0;
            bool extended = form == 0x00800090;
            if (!extended && form != 0x00000090) return false;
            bool accumulate = (_opcode & (1u << 21)) != 0;
            bool flags = (_opcode & (1u << 20)) != 0;
            bool signed = !extended || (_opcode & (1u << 22)) != 0;
            int high = (int)((_opcode >> 16) & 15), low = (int)((_opcode >> 12) & 15);
            Dynarec.Value source = Register((int)((_opcode >> 8) & 15));
            Dynarec.Value multiplier = Register((int)(_opcode & 15));
            if (!extended)
            {
                Dynarec.Value result = Binary(Dynarec.IrOp.Multiply, multiplier, source);
                if (accumulate) result = Add(result, Register(low));
                Register(high, result);
                if (flags) WriteNz(result);
            }
            else
            {
                Dynarec.Value result = EmitBinary(Dynarec.IrOp.Multiply, Wide(multiplier, signed), Wide(source, signed), Dynarec.DataType.I64);
                if (accumulate)
                {
                    Dynarec.Value old = EmitBinary(Dynarec.IrOp.Or,
                        EmitBinary(Dynarec.IrOp.ShiftLeft, Wide(Register(high)), U(Arm7DiCompilationConstants.RegisterBits), Dynarec.DataType.I64),
                        Wide(Register(low)), Dynarec.DataType.I64);
                    result = EmitBinary(Dynarec.IrOp.Add, result, old, Dynarec.DataType.I64);
                }
                Register(low, Low32(result));
                Register(high, High32(result));
                if (flags)
                {
                    Dynarec.Value zero = EmitBinary(Dynarec.IrOp.Equal, result, Constant(0UL), Dynarec.DataType.I32);
                    Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7DiCompilationConstants.Negative | Arm7DiCompilationConstants.Zero)),
                        Or(And(Register(high), Arm7DiCompilationConstants.Negative), Choose(zero, U(Arm7DiCompilationConstants.Zero), U(0)))));
                }
            }
            Charge(MultiplyTicks(source, signed, accumulate));
            Complete();
            return true;
        }
    }
}
