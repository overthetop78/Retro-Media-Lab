using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using R = RetroMediaLab.Chips.Common.Dynarec.X64.Register;
using A = RetroMediaLab.Chips.Common.Dynarec.X64.Arithmetic;
using W = RetroMediaLab.Chips.Common.Dynarec.X64.Width;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26NativeCompiler
{
    private static byte[] EmitX64(DataInstruction data)
    {
        var emitter = new X64.Emitter();
        var context = Native.Platform.CallingConvention switch
        {
            Native.CallingConvention.WindowsX64 => R.Rcx,
            Native.CallingConvention.LinuxX64SystemV => R.Rdi,
            _ => throw new PlatformNotSupportedException()
        };
        const R left = R.Rax, right = R.Rdx;
        emitter.Load(context, data.Left * C.WordBytes, left, W.Dword);
        if (data.Immediate) emitter.MoveImmediate(data.Value, right, W.Dword);
        else emitter.Load(context, data.Right * C.WordBytes, right, W.Dword);
        var result = left;
        switch (data.Operation)
        {
            case ArmDataOperation.And: emitter.Binary(A.And, right, left, W.Dword); break;
            case ArmDataOperation.ExclusiveOr: emitter.Binary(A.Xor, right, left, W.Dword); break;
            case ArmDataOperation.Subtract: emitter.Binary(A.Subtract, right, left, W.Dword); break;
            case ArmDataOperation.ReverseSubtract:
                emitter.Binary(A.Subtract, left, right, W.Dword); result = right; break;
            case ArmDataOperation.Add: emitter.Binary(A.Add, right, left, W.Dword); break;
            case ArmDataOperation.Or: emitter.Binary(A.Or, right, left, W.Dword); break;
            case ArmDataOperation.Move: result = right; break;
            case ArmDataOperation.BitClear:
                emitter.BinaryImmediate(A.Xor, -1, right, W.Dword);
                emitter.Binary(A.And, right, left, W.Dword); break;
            case ArmDataOperation.MoveNot:
                emitter.BinaryImmediate(A.Xor, -1, right, W.Dword); result = right; break;
            default: throw new InvalidOperationException();
        }
        emitter.Store(result, context, data.Destination * C.WordBytes, W.Dword);
        emitter.Return();
        return emitter.ToArray();
    }
}
