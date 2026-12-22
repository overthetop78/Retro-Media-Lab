using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private bool TryEmitMemory(Sh4ShilOpcode op)
    {
        if (op.Operation is not (shop_readm or shop_writem)) return false;
        int bytes = checked((int)op.Size);
        if (bytes is not (1 or 2 or 4 or 8))
            throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
        Dynarec.Value address = Read(op.Source1);
        if (!op.Source3.IsNull) address = Add(address, Read(op.Source3));
        Dynarec.Value wideAddress = Extend(address, false);
        Sh4CompilationConstants.Helper read = bytes switch
        {
            1 => Sh4CompilationConstants.Helper.Read8,
            2 => Sh4CompilationConstants.Helper.Read16,
            4 => Sh4CompilationConstants.Helper.Read32,
            _ => Sh4CompilationConstants.Helper.Read64
        };
        Sh4CompilationConstants.Helper write = bytes switch
        {
            1 => Sh4CompilationConstants.Helper.Write8,
            2 => Sh4CompilationConstants.Helper.Write16,
            4 => Sh4CompilationConstants.Helper.Write32,
            _ => Sh4CompilationConstants.Helper.Write64
        };
        Dynarec.MemoryAccess access = new(op.Operation == shop_readm
            ? Sh4CompilationConstants.RamReadSpace : Sh4CompilationConstants.VirtualSpace, bytes, 1, false,
            op.Operation == shop_readm && bytes < sizeof(uint), (int)read, (int)write);
        if (op.Operation == shop_readm)
        {
            Dynarec.Value value = ReadNativeMemory(wideAddress,
                bytes == sizeof(ulong) ? Dynarec.DataType.I64 : Dynarec.DataType.I32, access);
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
            Dynarec.Value value = Read(op.Source2);
            if (bytes == sizeof(ulong))
                value = EmitBinary(Dynarec.IrOp.Or, Extend(value, false),
                    EmitBinary(Dynarec.IrOp.ShiftLeft, Extend(Read(op.Source2, lane: 1), false),
                        U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64), Dynarec.DataType.I64);
            if (bytes >= sizeof(uint) && (_key.Mode & Sh4CompilationConstants.MmuMode) == 0)
            {
                Dynarec.Value queue = Binary(Dynarec.IrOp.Equal,
                    Binary(Dynarec.IrOp.ShiftRight, address, U(Sh4CompilationConstants.StoreQueueRegionShift)),
                    U(Sh4CompilationConstants.StoreQueueRegion));
                BeginIf(queue);
                Dynarec.Value queueAddress = Or(And(address, Sh4CompilationConstants.StoreQueueOffsetMask),
                    U(Sh4CompilationConstants.StoreQueueBase));
                WriteNativeMemory(Extend(queueAddress, false), value,
                    access with { Space = Sh4CompilationConstants.StoreQueueSpace });
                EndIf();
                BeginIf(Zero(queue));
                WriteNativeMemory(wideAddress, value, access);
                EndIf();
            }
            else WriteNativeMemory(wideAddress, value, access);
        }
        return true;
    }
}
