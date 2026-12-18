using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitCarry(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_adc:
            case shop_sbc:
            case shop_negc:
            {
                bool negate = op.Operation == shop_negc;
                J.Value left = negate ? _b.Constant(0UL) : Extend(Read(op.Source1), false);
                J.Value right = Extend(Read(negate ? op.Source1 : op.Source2), false);
                J.Value carry = Extend(Read(negate ? op.Source2 : op.Source3), false);
                J.Value rhs = _b.Binary(J.IrOp.Add, right, carry, J.IrType.I64);
                J.Value result = _b.Binary(op.Operation == shop_adc ? J.IrOp.Add : J.IrOp.Subtract,
                    left, rhs, J.IrType.I64);
                J.Value high = High(result);
                if (op.Operation != shop_adc) high = And(high, 1);
                Write(op.Destination, Low(result));
                Write(op.Destination2, high);
                return true;
            }
            case shop_rocl:
            case shop_rocr:
            {
                J.Value value = Read(op.Source1), carry = Read(op.Source2);
                bool left = op.Operation == shop_rocl;
                J.Value result = left
                    ? Or(Binary(J.IrOp.ShiftLeft, value, U(1)), carry)
                    : Or(Binary(J.IrOp.ShiftRight, value, U(1)), Binary(J.IrOp.ShiftLeft, carry, U(31)));
                J.Value outgoing = left ? Binary(J.IrOp.ShiftRight, value, U(31)) : And(value, 1);
                Write(op.Destination, result);
                Write(op.Destination2, outgoing);
                return true;
            }
            case shop_shld:
            case shop_shad:
            {
                J.Value value = Read(op.Source1), amount = Read(op.Source2);
                J.Value negative = _b.Binary(J.IrOp.LessSigned, amount, U(0), J.IrType.I32);
                J.Value zeroAmount = Zero(And(amount, 31));
                J.Value count = Add(And(Not(amount), 31), U(1));
                J.Value positive = Binary(J.IrOp.ShiftLeft, value, And(amount, 31));
                J.Value right = op.Operation == shop_shad
                    ? Binary(J.IrOp.ShiftArithmetic, value, _b.Choose(zeroAmount, U(31), count))
                    : _b.Choose(zeroAmount, U(0), Binary(J.IrOp.ShiftRight, value, count));
                Write(op.Destination, _b.Choose(negative, right, positive));
                return true;
            }
            default:
                return false;
        }
    }
}
