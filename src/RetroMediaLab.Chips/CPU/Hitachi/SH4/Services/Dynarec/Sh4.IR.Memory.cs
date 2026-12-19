using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitMemory(Sh4ShilOpcode op)
    {
        if (op.Operation is not (shop_readm or shop_writem)) return false;
        int bytes = checked((int)op.Size);
        if (bytes is not (1 or 2 or 4 or 8))
            throw new InvalidOperationException(N.ParameterError);
        J.Value address = Read(op.Source1);
        if (!op.Source3.IsNull) address = Add(address, Read(op.Source3));
        J.Value wideAddress = Extend(address, false);
        J.Access access = new(N.VirtualSpace, bytes, 1, J.ByteOrder.Little,
            op.Operation == shop_readm && bytes < sizeof(uint));
        if (op.Operation == shop_readm)
        {
            J.Value value = _b.Read(wideAddress, bytes == sizeof(ulong) ? J.IrType.I64 : J.IrType.I32, access, _callbackCycleOffset);
            if (bytes == sizeof(ulong))
            {
                // FMOV.D copies raw memory order, unlike arithmetic DR reconstruction.
                Write(op.Destination, Low(value), 0);
                Write(op.Destination, High(value), 1);
            }
            else Write(op.Destination, value);
        }
        else
        {
            J.Value value = Read(op.Source2);
            if (bytes == sizeof(ulong))
                value = _b.Binary(J.IrOp.Or, Extend(value, false),
                    _b.Binary(J.IrOp.ShiftLeft, Extend(Read(op.Source2, lane: 1), false),
                        U(N.RegisterBits), J.IrType.I64), J.IrType.I64);
            _b.Write(wideAddress, value, access, _callbackCycleOffset);
        }
        return true;
    }
}
