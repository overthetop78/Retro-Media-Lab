using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;
using R = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value Wide(J.Value value, bool signed = false)
            => _b.Unary(signed ? J.IrOp.SignExtend : J.IrOp.ZeroExtend, value, J.IrType.I64);
        private J.Value Low32(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
        private J.Value High32(J.Value value)
            => Low32(_b.Binary(J.IrOp.ShiftRight, value, U(N.RegisterBits), J.IrType.I64));
        private Shifted DataOperand()
        {
            if ((_opcode & (1u << 25)) != 0) return ImmediateOperand();
            int type = (int)((_opcode >> 5) & 3);
            int rm = (int)(_opcode & 15);
            if ((_opcode & (1u << 4)) == 0)
                return ShiftImmediate(Register(rm), type, (int)((_opcode >> 7) & 31), CarryIn);
            Charge(1);
            J.Value count = And(Register((int)((_opcode >> 8) & 15)), byte.MaxValue);
            Register(15, Add(Register(15), U(sizeof(uint))));
            return ShiftRegister(Register(rm), type, count, CarryIn);
        }
        private void FinishDataPc(bool restore)
        {
            if (restore)
            {
                Charge(1);
                Call(N.Helper.RestoreCpsr);
            }
            Register(15, And(Register(15), ~((uint)sizeof(uint) - 1)));
            Register(R.R15_ARM_NEXT, Register(15));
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
            J.Value left = Register(rn), right = operand.Value;
            J.Value result;
            J.Value carry = operand.Carry;
            J.Value overflow = U(0);
            bool arithmetic = operation is 2 or 3 or 4 or 5 or 6 or 7 or 10 or 11;
            if (arithmetic)
            {
                bool subtract = operation is 2 or 3 or 6 or 7 or 10;
                if (operation is 3 or 7) (left, right) = (right, left);
                J.Value extra = operation == 5 ? CarryIn : operation is 6 or 7 ? Sub(U(1), CarryIn) : U(0);
                J.Value first = Wide(left), second = _b.Binary(J.IrOp.Add, Wide(right), Wide(extra), J.IrType.I64);
                J.Value wide = _b.Binary(subtract ? J.IrOp.Subtract : J.IrOp.Add, first, second, J.IrType.I64);
                result = Low32(wide);
                carry = subtract
                    ? Equal(_b.Binary(J.IrOp.LessUnsigned, first, second, J.IrType.I32), 0)
                    : NonZero(High32(wide));
                J.Value signs = subtract ? Xor(left, right) : Not(Xor(left, right));
                overflow = NonZero(And(Binary(J.IrOp.And, signs, Xor(left, result)), N.Negative));
            }
            else result = operation switch
            {
                0 or 8 => Binary(J.IrOp.And, left, right),
                1 or 9 => Xor(left, right),
                12 => Or(left, right),
                13 => right,
                14 => Binary(J.IrOp.And, left, Not(right)),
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
        private J.Value MultiplyTicks(J.Value source, bool signed, bool accumulate)
        {
            J.Value magnitude = signed ? _b.Choose(NonZero(And(source, N.Negative)), Not(source), source) : source;
            uint first = accumulate ? 3u : 2u;
            return _b.Choose(Equal(And(magnitude, 0xFFFFFF00), 0), U(first),
                _b.Choose(Equal(And(magnitude, 0xFFFF0000), 0), U(first + 1),
                    _b.Choose(Equal(And(magnitude, 0xFF000000), 0), U(first + 2), U(first + 3))));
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
            J.Value source = Register((int)((_opcode >> 8) & 15));
            J.Value multiplier = Register((int)(_opcode & 15));
            if (!extended)
            {
                J.Value result = Binary(J.IrOp.Multiply, multiplier, source);
                if (accumulate) result = Add(result, Register(low));
                Register(high, result);
                if (flags) WriteNz(result);
            }
            else
            {
                J.Value result = _b.Binary(J.IrOp.Multiply, Wide(multiplier, signed), Wide(source, signed), J.IrType.I64);
                if (accumulate)
                {
                    J.Value old = _b.Binary(J.IrOp.Or,
                        _b.Binary(J.IrOp.ShiftLeft, Wide(Register(high)), U(N.RegisterBits), J.IrType.I64),
                        Wide(Register(low)), J.IrType.I64);
                    result = _b.Binary(J.IrOp.Add, result, old, J.IrType.I64);
                }
                Register(low, Low32(result));
                Register(high, High32(result));
                if (flags)
                {
                    J.Value zero = _b.Binary(J.IrOp.Equal, result, _b.Constant(0UL), J.IrType.I32);
                    Register(R.RN_PSR_FLAGS, Or(And(Flags, ~(N.Negative | N.Zero)),
                        Or(And(Register(high), N.Negative), _b.Choose(zero, U(N.Zero), U(0)))));
                }
            }
            Charge(MultiplyTicks(source, signed, accumulate));
            Complete();
            return true;
        }
    }
}
