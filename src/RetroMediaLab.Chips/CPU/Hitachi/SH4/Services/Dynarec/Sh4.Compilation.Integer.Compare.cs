using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitComparison(Sh4ShilOpcode op)
    {
        if (op.Operation is not (shop_test or shop_seteq or shop_setge or shop_setgt or
            shop_setae or shop_setab or shop_setpeq))
            return false;
        Dynarec.Value left = Read(op.Source1), right = Read(op.Source2);
        Dynarec.Value result;
        switch (op.Operation)
        {
            case shop_test: result = Zero(Binary(Dynarec.IrOp.And, left, right)); break;
            case shop_seteq: result = EmitBinary(Dynarec.IrOp.Equal, left, right, Dynarec.DataType.I32); break;
            case shop_setgt: result = EmitBinary(Dynarec.IrOp.LessSigned, right, left, Dynarec.DataType.I32); break;
            case shop_setab: result = EmitBinary(Dynarec.IrOp.LessUnsigned, right, left, Dynarec.DataType.I32); break;
            case shop_setge: result = Zero(EmitBinary(Dynarec.IrOp.LessSigned, left, right, Dynarec.DataType.I32)); break;
            case shop_setae: result = Zero(EmitBinary(Dynarec.IrOp.LessUnsigned, left, right, Dynarec.DataType.I32)); break;
            default:
            {
                Dynarec.Value difference = Xor(left, right);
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
