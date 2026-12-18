using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private ref uint JitScratch(N.Temporary slot)
        => ref _registers[N.Scratch(slot) / sizeof(uint)];

    private void PrepareJitInstruction()
    {
        // The same lookup as the source dispatcher validates IR before caching it.
        uint group = InstructionMap[(int)REG_IR];
        JitScratch(N.Temporary.LatchedOpcode) = REG_IR;
        JitScratch(N.Temporary.InstructionGroup) = group;
        JitScratch(N.Temporary.Point) = (uint)N.Point.Execute;
    }

    private J.Key GetJitKey()
    {
        uint group = JitScratch(N.Temporary.InstructionGroup);
        uint opcode = JitScratch(N.Temporary.LatchedOpcode);
        ulong mode = (ulong)JitScratch(N.Temporary.Point)
            | ((ulong)opcode << N.OpcodeShift)
            | ((ulong)group << N.GroupShift);
        ulong variant = 0;
        Span<byte> bytes = MemoryMarshal.AsBytes(_registers.AsSpan());
        MemoryMarshal.Write(bytes[N.ModeOffset..], in mode);
        MemoryMarshal.Write(bytes[N.VariantOffset..], in variant);
        return new(REG_PC, mode, variant);
    }

    private unsafe nint JitStatePointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_registers));
}
