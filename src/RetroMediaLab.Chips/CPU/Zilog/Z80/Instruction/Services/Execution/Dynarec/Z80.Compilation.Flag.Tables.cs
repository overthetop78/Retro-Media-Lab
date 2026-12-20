using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.MemorySpaceSpec[] Layouts =
        [
            .. Z80CompilationFlags.CreateLayouts(Z80InstructionCompilationConstants.FirstFlagsSpace),
            new(Z80InstructionCompilationConstants.DataReadSpace, Z80InstructionCompilationConstants.StateBits, Z80InstructionCompilationConstants.WindowPageShift),
            new(Z80InstructionCompilationConstants.DataWriteSpace, Z80InstructionCompilationConstants.StateBits, Z80InstructionCompilationConstants.WindowPageShift),
            new(Z80InstructionCompilationConstants.CodeReadSpace, Z80InstructionCompilationConstants.StateBits, Z80InstructionCompilationConstants.WindowPageShift),
            new(Z80InstructionCompilationConstants.CodeSpace, Z80InstructionCompilationConstants.WordBits, Z80InstructionCompilationConstants.WindowPageShift)
        ];

        private void MapFlagsTables(Dynarec.GuestMemory memory)
            => Z80CompilationFlags.Map(memory, Z80InstructionCompilationConstants.FirstFlagsSpace);
    }
}

