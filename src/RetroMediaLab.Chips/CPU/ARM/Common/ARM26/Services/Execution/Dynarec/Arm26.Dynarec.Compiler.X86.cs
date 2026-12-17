using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using R = RetroMediaLab.Chips.Common.Dynarec.X86.Register;
using A = RetroMediaLab.Chips.Common.Dynarec.X86.Arithmetic;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26NativeCompiler
{
    private static byte[] EmitX86(DataInstruction data)
    {
        if (Native.Platform.CallingConvention is not
            (Native.CallingConvention.WindowsX86Cdecl or Native.CallingConvention.LinuxX86Cdecl))
            throw new PlatformNotSupportedException();
        var emitter = new X86.Emitter();
        const R context = R.Ecx, left = R.Eax, right = R.Edx;
        // cdecl : l'unique argument suit l'adresse de retour.
        emitter.Load(R.Esp, sizeof(uint), context);
        emitter.Load(context, data.Left * C.WordBytes, left);
        if (data.Immediate) emitter.MoveImmediate(data.Value, right);
        else emitter.Load(context, data.Right * C.WordBytes, right);
        var result = left;
        switch (data.Operation)
        {
            case ArmDataOperation.And: emitter.Binary(A.And, right, left); break;
            case ArmDataOperation.ExclusiveOr: emitter.Binary(A.Xor, right, left); break;
            case ArmDataOperation.Subtract: emitter.Binary(A.Subtract, right, left); break;
            case ArmDataOperation.ReverseSubtract:
                emitter.Binary(A.Subtract, left, right); result = right; break;
            case ArmDataOperation.Add: emitter.Binary(A.Add, right, left); break;
            case ArmDataOperation.Or: emitter.Binary(A.Or, right, left); break;
            case ArmDataOperation.Move: result = right; break;
            case ArmDataOperation.BitClear:
                emitter.BinaryImmediate(A.Xor, -1, right);
                emitter.Binary(A.And, right, left); break;
            case ArmDataOperation.MoveNot:
                emitter.BinaryImmediate(A.Xor, -1, right); result = right; break;
            default: throw new InvalidOperationException();
        }
        emitter.Store(result, context, data.Destination * C.WordBytes);
        emitter.Return();
        return emitter.ToArray();
    }
}
