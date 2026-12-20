using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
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
                Dynarec.Value left = negate ? Constant(0UL) : Extend(Read(op.Source1), false);
                Dynarec.Value right = Extend(Read(negate ? op.Source1 : op.Source2), false);
                Dynarec.Value carry = Extend(Read(negate ? op.Source2 : op.Source3), false);
                Dynarec.Value rhs = EmitBinary(Dynarec.IrOp.Add, right, carry, Dynarec.DataType.I64);
                Dynarec.Value result = EmitBinary(op.Operation == shop_adc ? Dynarec.IrOp.Add : Dynarec.IrOp.Subtract,
                    left, rhs, Dynarec.DataType.I64);
                Dynarec.Value high = High(result);
                if (op.Operation != shop_adc) high = And(high, 1);
                Write(op.Destination, Low(result));
                Write(op.Destination2, high);
                return true;
            }
            case shop_rocl:
            case shop_rocr:
            {
                Dynarec.Value value = Read(op.Source1), carry = Read(op.Source2);
                bool left = op.Operation == shop_rocl;
                Dynarec.Value result = left
                    ? Or(Binary(Dynarec.IrOp.ShiftLeft, value, U(1)), carry)
                    : Or(Binary(Dynarec.IrOp.ShiftRight, value, U(1)), Binary(Dynarec.IrOp.ShiftLeft, carry, U(31)));
                Dynarec.Value outgoing = left ? Binary(Dynarec.IrOp.ShiftRight, value, U(31)) : And(value, 1);
                Write(op.Destination, result);
                Write(op.Destination2, outgoing);
                return true;
            }
            case shop_shld:
            case shop_shad:
            {
                Dynarec.Value value = Read(op.Source1), amount = Read(op.Source2);
                Dynarec.Value negative = EmitBinary(Dynarec.IrOp.LessSigned, amount, U(0), Dynarec.DataType.I32);
                Dynarec.Value zeroAmount = Zero(And(amount, 31));
                Dynarec.Value count = Add(And(Not(amount), 31), U(1));
                Dynarec.Value positive = Binary(Dynarec.IrOp.ShiftLeft, value, And(amount, 31));
                Dynarec.Value right = op.Operation == shop_shad
                    ? Binary(Dynarec.IrOp.ShiftArithmetic, value, Choose(zeroAmount, U(31), count))
                    : Choose(zeroAmount, U(0), Binary(Dynarec.IrOp.ShiftRight, value, count));
                Write(op.Destination, Choose(negative, right, positive));
                return true;
            }
            default:
                return false;
        }
    }
}
