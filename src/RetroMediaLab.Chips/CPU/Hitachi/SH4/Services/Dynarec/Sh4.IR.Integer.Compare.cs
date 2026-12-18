using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitComparison(Sh4ShilOpcode op)
    {
        if (op.Operation is not (shop_test or shop_seteq or shop_setge or shop_setgt or
            shop_setae or shop_setab or shop_setpeq))
            return false;
        J.Value left = Read(op.Source1), right = Read(op.Source2);
        J.Value result;
        switch (op.Operation)
        {
            case shop_test: result = Zero(Binary(J.IrOp.And, left, right)); break;
            case shop_seteq: result = _b.Binary(J.IrOp.Equal, left, right, J.IrType.I32); break;
            case shop_setgt: result = _b.Binary(J.IrOp.LessSigned, right, left, J.IrType.I32); break;
            case shop_setab: result = _b.Binary(J.IrOp.LessUnsigned, right, left, J.IrType.I32); break;
            case shop_setge: result = Zero(_b.Binary(J.IrOp.LessSigned, left, right, J.IrType.I32)); break;
            case shop_setae: result = Zero(_b.Binary(J.IrOp.LessUnsigned, left, right, J.IrType.I32)); break;
            default:
            {
                J.Value difference = Xor(left, right);
                result = U(0);
                for (int octet = 0; octet < sizeof(uint); octet++)
                    result = Or(result, Zero(And(difference, 0xFFu << (octet * 8))));
                break;
            }
        }
        Write(op.Destination, result);
        return true;
    }
}
