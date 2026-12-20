using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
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
                Dynarec.Value first = Read(op.Source1, lane: 0);
                Dynarec.Value second = Read(op.Source1, lane: 1);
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
                Dynarec.IrOp operation = op.Operation switch
                {
                    shop_and => Dynarec.IrOp.And,
                    shop_or => Dynarec.IrOp.Or,
                    shop_xor => Dynarec.IrOp.Xor,
                    shop_add => Dynarec.IrOp.Add,
                    shop_sub => Dynarec.IrOp.Subtract,
                    shop_shl => Dynarec.IrOp.ShiftLeft,
                    shop_shr => Dynarec.IrOp.ShiftRight,
                    shop_sar => Dynarec.IrOp.ShiftArithmetic,
                    shop_ror => Dynarec.IrOp.RotateRight,
                    _ => Dynarec.IrOp.Multiply
                };
                Write(op.Destination, Binary(operation, Read(op.Source1), Read(op.Source2)));
                return true;
            }
            case shop_ext_s8:
            case shop_ext_s16:
            {
                uint shift = op.Operation == shop_ext_s8 ? 24u : 16u;
                Dynarec.Value value = Binary(Dynarec.IrOp.ShiftLeft, Read(op.Source1), U(shift));
                Write(op.Destination, Binary(Dynarec.IrOp.ShiftArithmetic, value, U(shift)));
                return true;
            }
            case shop_mul_u16:
            case shop_mul_s16:
            {
                Dynarec.Value left = Read(op.Source1), right = Read(op.Source2);
                if (op.Operation == shop_mul_s16)
                {
                    left = Binary(Dynarec.IrOp.ShiftArithmetic, Binary(Dynarec.IrOp.ShiftLeft, left, U(16)), U(16));
                    right = Binary(Dynarec.IrOp.ShiftArithmetic, Binary(Dynarec.IrOp.ShiftLeft, right, U(16)), U(16));
                }
                else
                {
                    left = And(left, 0xFFFF);
                    right = And(right, 0xFFFF);
                }
                Write(op.Destination, Binary(Dynarec.IrOp.Multiply, left, right));
                return true;
            }
            case shop_mul_u64:
            case shop_mul_s64:
            {
                bool signed = op.Operation == shop_mul_s64;
                Dynarec.Value product = EmitBinary(Dynarec.IrOp.Multiply,
                    Extend(Read(op.Source1), signed), Extend(Read(op.Source2), signed), Dynarec.DataType.I64);
                Write(op.Destination, Low(product));
                Write(op.Destination2, High(product));
                return true;
            }
            case shop_swaplb:
            {
                Dynarec.Value value = Read(op.Source1);
                Write(op.Destination, Or(And(value, 0xFFFF0000),
                    Or(Binary(Dynarec.IrOp.ShiftLeft, And(value, 255), U(8)),
                        And(Binary(Dynarec.IrOp.ShiftRight, value, U(8)), 255))));
                return true;
            }
            case shop_xtrct:
                Write(op.Destination, Or(Binary(Dynarec.IrOp.ShiftRight, Read(op.Source1), U(16)),
                    Binary(Dynarec.IrOp.ShiftLeft, Read(op.Source2), U(16))));
                return true;
            default:
                return false;
        }
    }
}
