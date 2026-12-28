using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private ref uint JitScratch(M68000NativeConstants.Temporary slot)
        => ref _registers[M68000NativeConstants.Scratch(slot) / sizeof(uint)];

    private void PrepareJitInstruction()
    {
        // The same lookup as the source dispatcher validates IR before caching it.
        uint group = InstructionMap[(int)REG_IR];
        JitScratch(M68000NativeConstants.Temporary.InstructionGroup) = group;
        JitScratch(M68000NativeConstants.Temporary.Point) = (uint)M68000NativeConstants.Point.Execute;
    }

    // The emitter specializes only the handler. Operands come from the live IR,
    // and PC-relative operations and completed exits use the real program counter.
    private ulong HandlerAddress => (ulong)JitScratch(M68000NativeConstants.Temporary.InstructionGroup)
        << M68000NativeConstants.InstructionAlignmentShift;

    private Dynarec.TranslationLocation GetJitKey()
    {
        ulong mode = JitScratch(M68000NativeConstants.Temporary.Point);
        ulong variant = (_useNativeGuestRegisters ? 1UL : 0UL) | (_useNativeStableCode ? 2UL : 0UL);
        Span<byte> bytes = MemoryMarshal.AsBytes(_registers.AsSpan());
        MemoryMarshal.Write(bytes[M68000NativeConstants.ModeOffset..], in mode);
        MemoryMarshal.Write(bytes[M68000NativeConstants.VariantOffset..], in variant);
        ulong address = mode == (ulong)M68000NativeConstants.Point.Execute ? HandlerAddress : REG_PC;
        return new(address, mode, variant, 0);
    }

    private unsafe nint JitStatePointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_registers));
}
