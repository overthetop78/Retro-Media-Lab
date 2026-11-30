using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Compilation.X64;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4BlockEndType;
using static Sh4ShilOperation;
using static X64Register;
using static X64Width;

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4X64Recompiler
{
    private static void HandleSh4Exception(Sh4Context context, Sh4InstructionException exception, uint pc)
    {
        if ((pc & 1) != 0)
        {
            exception.AdjustForDelaySlot();
            pc--;
        }
        context.RaiseException(pc, exception.Event);
        context.CycleCounter += 4;
        HandleExceptionEntry();
    }

    [UnmanagedCallersOnly]
    internal static void InterpreterFallback(nint contextAddress, ushort opcode, nuint handler, uint pc)
    {
        Sh4Context context = Sh4Context.FromNative(contextAddress);
        try { ((delegate* unmanaged<nint, uint, void>)handler)(contextAddress, opcode); }
        catch (Sh4InstructionException exception) { HandleSh4Exception(context, exception, pc); }
    }

    [UnmanagedCallersOnly]
    internal static void WriteStoreQueueWithMmu(uint address, nint contextAddress, uint pc)
    {
        Sh4Context context = Sh4Context.FromNative(contextAddress);
        try { ((delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter)(address, contextAddress); }
        catch (Sh4InstructionException exception) { HandleSh4Exception(context, exception, pc); }
    }
}
#endif
