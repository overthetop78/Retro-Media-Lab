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
        JitScratch(M68000NativeConstants.Temporary.LatchedOpcode) = REG_IR;
        JitScratch(M68000NativeConstants.Temporary.InstructionGroup) = group;
        JitScratch(M68000NativeConstants.Temporary.Point) = (uint)M68000NativeConstants.Point.Execute;
    }

    private Dynarec.TranslationLocation GetJitKey()
    {
        uint group = JitScratch(M68000NativeConstants.Temporary.InstructionGroup);
        uint opcode = JitScratch(M68000NativeConstants.Temporary.LatchedOpcode);
        ulong mode = (ulong)JitScratch(M68000NativeConstants.Temporary.Point)
            | ((ulong)opcode << M68000NativeConstants.OpcodeShift)
            | ((ulong)group << M68000NativeConstants.GroupShift);
        ulong variant = (_useNativeGuestRegisters ? 1UL : 0UL) | (_useNativeStableCode ? 2UL : 0UL);
        Span<byte> bytes = MemoryMarshal.AsBytes(_registers.AsSpan());
        MemoryMarshal.Write(bytes[M68000NativeConstants.ModeOffset..], in mode);
        MemoryMarshal.Write(bytes[M68000NativeConstants.VariantOffset..], in variant);
        return new(REG_PC, mode, variant, 0);
    }

    private unsafe nint JitStatePointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_registers));
}
