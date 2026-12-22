using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{


    private Dynarec.Value CallValue(Sh4CompilationConstants.Helper helper, Dynarec.DataType result, params Dynarec.Value[] values)
        => CallService(helper, result, values);

    private bool TryEmitSpecialFloating(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_frswap:
            {
                var first = new Dynarec.Value[16];
                var second = new Dynarec.Value[16];
                for (int lane = 0; lane < 16; lane++)
                {
                    first[lane] = Read(op.Source1, lane: lane);
                    second[lane] = Read(op.Source2, lane: lane);
                }
                for (int lane = 0; lane < 16; lane++)
                {
                    Write(op.Destination, first[lane], lane);
                    Write(op.Destination2, second[lane], lane);
                }
                return true;
            }
            case shop_fsca:
            {
                Dynarec.Value phase = And(Read(op.Source1), ushort.MaxValue);
                Dynarec.Value offset = Binary(Dynarec.IrOp.ShiftLeft, phase, U(3));
                Dynarec.Value pair = ReadNativeMemory(
                    Extend(offset, false),
                    Dynarec.DataType.I64,
                    new Dynarec.MemoryAccess(
                        Sh4CompilationConstants.FscaSpace,
                        sizeof(ulong), sizeof(ulong), false, false,
                        (int)Sh4CompilationConstants.Helper.ReadFsca64));
                Write(op.Destination, Low(pair), 0);
                Write(op.Destination, High(pair), 1);
                return true;
            }
            case shop_fmac:
            case shop_fsrra:
                EmitProtectedFloating(op);
                return true;
            case shop_fipr:
            {
                Dynarec.Value result = CallValue(Sh4CompilationConstants.Helper.FloatInnerProduct, Dynarec.DataType.I32,
                    U(op.Source1.GetRegisterOffset()), U(op.Source2.GetRegisterOffset()));
                Write(op.Destination, result);
                return true;
            }
            case shop_ftrv:
                Call(Sh4CompilationConstants.Helper.FloatTransform, U(op.Destination.GetRegisterOffset()),
                    U(op.Source1.GetRegisterOffset()), U(op.Source2.GetRegisterOffset()));
                return true;
            case shop_cvt_f2i_t:
            case shop_cvt_i2f_n:
            case shop_cvt_i2f_z:
                Write(op.Destination, CallValue(Sh4CompilationConstants.Helper.FloatConvert, Dynarec.DataType.I32,
                    U((uint)op.Operation), Read(op.Source1)));
                return true;
            default:
                return false;
        }
    }
}
