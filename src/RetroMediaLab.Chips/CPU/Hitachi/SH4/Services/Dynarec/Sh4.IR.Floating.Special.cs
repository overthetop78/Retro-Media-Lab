using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private static bool HardwareFmaAvailable => Native.Platform.Current.Architecture == Native.Architecture.Arm64
        || (Native.Platform.Current.Features & Native.HostFeatures.Fma) != 0;

    private J.Value CallValue(N.Helper helper, J.IrType result, params J.Value[] values)
        => _b.Call((int)helper, result, values, _callbackCycleOffset);

    private bool TryEmitSpecialFloating(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_frswap:
            {
                var first = new J.Value[16];
                var second = new J.Value[16];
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
                J.Value pair = CallValue(N.Helper.FloatSineCosine, J.IrType.I64, Read(op.Source1));
                Write(op.Destination, Low(pair), 0);
                Write(op.Destination, High(pair), 1);
                return true;
            }
            case shop_fmac:
            {
                if (HardwareFmaAvailable)
                {
                    J.Value result = _b.FusedMultiplyAdd(Floating(op.Source1, false),
                        Floating(op.Source2, false), Floating(op.Source3, false));
                    WriteFloating(op.Destination, result, false, normalizeNaN: true);
                }
                else
                {
                    J.Value result = CallValue(N.Helper.FloatFusedMultiplyAdd, J.IrType.I32,
                        Read(op.Source1), Read(op.Source2), Read(op.Source3));
                    Write(op.Destination, result);
                }
                return true;
            }
            case shop_fsrra:
            {
                J.Value root = _b.Unary(J.IrOp.FloatSqrt, Floating(op.Source1, false), J.IrType.F32);
                J.Value one = _b.Unary(J.IrOp.Bitcast, U(0x3F800000), J.IrType.F32);
                WriteFloating(op.Destination, Binary(J.IrOp.FloatDivide, one, root), false, normalizeNaN: false);
                return true;
            }
            case shop_fipr:
            {
                J.Value result = CallValue(N.Helper.FloatInnerProduct, J.IrType.I32,
                    U(op.Source1.GetRegisterOffset()), U(op.Source2.GetRegisterOffset()));
                Write(op.Destination, result);
                return true;
            }
            case shop_ftrv:
                Call(N.Helper.FloatTransform, U(op.Destination.GetRegisterOffset()),
                    U(op.Source1.GetRegisterOffset()), U(op.Source2.GetRegisterOffset()));
                return true;
            case shop_cvt_f2i_t:
            case shop_cvt_i2f_n:
            case shop_cvt_i2f_z:
                Write(op.Destination, CallValue(N.Helper.FloatConvert, J.IrType.I32,
                    U((uint)op.Operation), Read(op.Source1)));
                return true;
            default:
                return false;
        }
    }
}
