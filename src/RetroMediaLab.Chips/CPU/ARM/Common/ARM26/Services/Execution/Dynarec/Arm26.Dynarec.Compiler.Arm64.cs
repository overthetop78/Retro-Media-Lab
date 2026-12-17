using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using R = RetroMediaLab.Chips.Common.Dynarec.Arm64.Register;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26NativeCompiler
{
    private static byte[] EmitArm64(DataInstruction data)
    {
        if (Native.Platform.CallingConvention is not
            (Native.CallingConvention.WindowsArm64 or Native.CallingConvention.LinuxArm64))
            throw new PlatformNotSupportedException();
        var emitter = new Arm64.Emitter();
        const R context = R.X0, left = R.X1, right = R.X2, scratch = R.X3;
        emitter.Load(context, data.Left * C.WordBytes, left, C.WordBytes);
        if (data.Immediate) emitter.MoveImmediate(data.Value, right, wide: false);
        else emitter.Load(context, data.Right * C.WordBytes, right, C.WordBytes);
        var result = left;
        switch (data.Operation)
        {
            case ArmDataOperation.And: emitter.And(left, right, left, wide: false); break;
            case ArmDataOperation.ExclusiveOr: emitter.Xor(left, right, left, wide: false); break;
            case ArmDataOperation.Subtract: emitter.Subtract(left, right, left, wide: false); break;
            case ArmDataOperation.ReverseSubtract: emitter.Subtract(right, left, left, wide: false); break;
            case ArmDataOperation.Add: emitter.Add(left, right, left, wide: false); break;
            case ArmDataOperation.Or: emitter.Or(left, right, left, wide: false); break;
            case ArmDataOperation.Move: result = right; break;
            case ArmDataOperation.BitClear:
                emitter.MoveImmediate(uint.MaxValue, scratch, wide: false);
                emitter.Xor(right, scratch, right, wide: false);
                emitter.And(left, right, left, wide: false); break;
            case ArmDataOperation.MoveNot:
                emitter.MoveImmediate(uint.MaxValue, scratch, wide: false);
                emitter.Xor(right, scratch, right, wide: false); result = right; break;
            default: throw new InvalidOperationException();
        }
        emitter.Store(result, context, data.Destination * C.WordBytes, C.WordBytes);
        emitter.Return();
        return emitter.ToArray();
    }
}
