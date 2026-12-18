using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitInteger(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_mov32:
                Write(op.Destination, Read(op.Source1));
                return true;
            case shop_mov64:
            {
                J.Value first = Read(op.Source1, lane: 0);
                J.Value second = Read(op.Source1, lane: 1);
                Write(op.Destination, first, 0);
                Write(op.Destination, second, 1);
                return true;
            }
            case shop_not:
                Write(op.Destination, Not(Read(op.Source1)));
                return true;
            case shop_neg:
                Write(op.Destination, Sub(U(0), Read(op.Source1)));
                return true;
            case shop_and:
            case shop_or:
            case shop_xor:
            case shop_add:
            case shop_sub:
            case shop_shl:
            case shop_shr:
            case shop_sar:
            case shop_ror:
            case shop_mul_i32:
            {
                J.IrOp operation = op.Operation switch
                {
                    shop_and => J.IrOp.And,
                    shop_or => J.IrOp.Or,
                    shop_xor => J.IrOp.Xor,
                    shop_add => J.IrOp.Add,
                    shop_sub => J.IrOp.Subtract,
                    shop_shl => J.IrOp.ShiftLeft,
                    shop_shr => J.IrOp.ShiftRight,
                    shop_sar => J.IrOp.ShiftArithmetic,
                    shop_ror => J.IrOp.RotateRight,
                    _ => J.IrOp.Multiply
                };
                Write(op.Destination, Binary(operation, Read(op.Source1), Read(op.Source2)));
                return true;
            }
            case shop_ext_s8:
            case shop_ext_s16:
            {
                uint shift = op.Operation == shop_ext_s8 ? 24u : 16u;
                J.Value value = Binary(J.IrOp.ShiftLeft, Read(op.Source1), U(shift));
                Write(op.Destination, Binary(J.IrOp.ShiftArithmetic, value, U(shift)));
                return true;
            }
            case shop_mul_u16:
            case shop_mul_s16:
            {
                J.Value left = Read(op.Source1), right = Read(op.Source2);
                if (op.Operation == shop_mul_s16)
                {
                    left = Binary(J.IrOp.ShiftArithmetic, Binary(J.IrOp.ShiftLeft, left, U(16)), U(16));
                    right = Binary(J.IrOp.ShiftArithmetic, Binary(J.IrOp.ShiftLeft, right, U(16)), U(16));
                }
                else
                {
                    left = And(left, 0xFFFF);
                    right = And(right, 0xFFFF);
                }
                Write(op.Destination, Binary(J.IrOp.Multiply, left, right));
                return true;
            }
            case shop_mul_u64:
            case shop_mul_s64:
            {
                bool signed = op.Operation == shop_mul_s64;
                J.Value product = _b.Binary(J.IrOp.Multiply,
                    Extend(Read(op.Source1), signed), Extend(Read(op.Source2), signed), J.IrType.I64);
                Write(op.Destination, Low(product));
                Write(op.Destination2, High(product));
                return true;
            }
            case shop_swaplb:
            {
                J.Value value = Read(op.Source1);
                Write(op.Destination, Or(And(value, 0xFFFF0000),
                    Or(Binary(J.IrOp.ShiftLeft, And(value, 255), U(8)),
                        And(Binary(J.IrOp.ShiftRight, value, U(8)), 255))));
                return true;
            }
            case shop_xtrct:
                Write(op.Destination, Or(Binary(J.IrOp.ShiftRight, Read(op.Source1), U(16)),
                    Binary(J.IrOp.ShiftLeft, Read(op.Source2), U(16))));
                return true;
            default:
                return false;
        }
    }
}
