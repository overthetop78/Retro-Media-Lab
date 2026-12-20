using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private JitApi.Value Wide(JitApi.Value value, bool signed = false)
            => _b.Unary(signed ? JitApi.IrOp.SignExtend : JitApi.IrOp.ZeroExtend, value, JitApi.IrType.I64);
        private JitApi.Value Low32(JitApi.Value value) => _b.Unary(JitApi.IrOp.Truncate, value, JitApi.IrType.I32);
        private JitApi.Value High32(JitApi.Value value)
            => Low32(_b.Binary(JitApi.IrOp.ShiftRight, value, U(Arm7JitConstants.RegisterBits), JitApi.IrType.I64));
        private Shifted DataOperand()
        {
            if ((_opcode & (1u << 25)) != 0) return ImmediateOperand();
            int type = (int)((_opcode >> 5) & 3);
            int rm = (int)(_opcode & 15);
            if ((_opcode & (1u << 4)) == 0)
                return ShiftImmediate(Register(rm), type, (int)((_opcode >> 7) & 31), CarryIn);
            Charge(1);
            JitApi.Value count = And(Register((int)((_opcode >> 8) & 15)), byte.MaxValue);
            Register(15, Add(Register(15), U(sizeof(uint))));
            return ShiftRegister(Register(rm), type, count, CarryIn);
        }
        private void FinishDataPc(bool restore)
        {
            if (restore)
            {
                Charge(1);
                Call(Arm7JitConstants.Helper.RestoreCpsr);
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
            JitApi.Value left = Register(rn), right = operand.Value;
            JitApi.Value result;
            JitApi.Value carry = operand.Carry;
            JitApi.Value overflow = U(0);
            bool arithmetic = operation is 2 or 3 or 4 or 5 or 6 or 7 or 10 or 11;
            if (arithmetic)
            {
                bool subtract = operation is 2 or 3 or 6 or 7 or 10;
                if (operation is 3 or 7) (left, right) = (right, left);
                JitApi.Value extra = operation == 5 ? CarryIn : operation is 6 or 7 ? Sub(U(1), CarryIn) : U(0);
                JitApi.Value first = Wide(left), second = _b.Binary(JitApi.IrOp.Add, Wide(right), Wide(extra), JitApi.IrType.I64);
                JitApi.Value wide = _b.Binary(subtract ? JitApi.IrOp.Subtract : JitApi.IrOp.Add, first, second, JitApi.IrType.I64);
                result = Low32(wide);
                carry = subtract
                    ? Equal(_b.Binary(JitApi.IrOp.LessUnsigned, first, second, JitApi.IrType.I32), 0)
                    : NonZero(High32(wide));
                JitApi.Value signs = subtract ? Xor(left, right) : Not(Xor(left, right));
                overflow = NonZero(And(Binary(JitApi.IrOp.And, signs, Xor(left, result)), Arm7JitConstants.Negative));
            }
            else result = operation switch
            {
                0 or 8 => Binary(JitApi.IrOp.And, left, right),
                1 or 9 => Xor(left, right),
                12 => Or(left, right),
                13 => right,
                14 => Binary(JitApi.IrOp.And, left, Not(right)),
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
        private JitApi.Value MultiplyTicks(JitApi.Value source, bool signed, bool accumulate)
        {
            JitApi.Value magnitude = signed ? _b.Choose(NonZero(And(source, Arm7JitConstants.Negative)), Not(source), source) : source;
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
            JitApi.Value source = Register((int)((_opcode >> 8) & 15));
            JitApi.Value multiplier = Register((int)(_opcode & 15));
            if (!extended)
            {
                JitApi.Value result = Binary(JitApi.IrOp.Multiply, multiplier, source);
                if (accumulate) result = Add(result, Register(low));
                Register(high, result);
                if (flags) WriteNz(result);
            }
            else
            {
                JitApi.Value result = _b.Binary(JitApi.IrOp.Multiply, Wide(multiplier, signed), Wide(source, signed), JitApi.IrType.I64);
                if (accumulate)
                {
                    JitApi.Value old = _b.Binary(JitApi.IrOp.Or,
                        _b.Binary(JitApi.IrOp.ShiftLeft, Wide(Register(high)), U(Arm7JitConstants.RegisterBits), JitApi.IrType.I64),
                        Wide(Register(low)), JitApi.IrType.I64);
                    result = _b.Binary(JitApi.IrOp.Add, result, old, JitApi.IrType.I64);
                }
                Register(low, Low32(result));
                Register(high, High32(result));
                if (flags)
                {
                    JitApi.Value zero = _b.Binary(JitApi.IrOp.Equal, result, _b.Constant(0UL), JitApi.IrType.I32);
                    Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7JitConstants.Negative | Arm7JitConstants.Zero)),
                        Or(And(Register(high), Arm7JitConstants.Negative), _b.Choose(zero, U(Arm7JitConstants.Zero), U(0)))));
                }
            }
            Charge(MultiplyTicks(source, signed, accumulate));
            Complete();
            return true;
        }
    }
}
