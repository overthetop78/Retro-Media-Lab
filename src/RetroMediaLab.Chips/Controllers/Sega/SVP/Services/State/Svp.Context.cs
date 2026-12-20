namespace RetroMediaLab.Chips.Controllers.Sega.SVP;

public sealed partial class Svp
{
    public int ContextSize => InstructionRamBytes + DramBytes + ProcessorStateBytes;

    public int SaveContext(Span<byte> state)
    {
        InstructionRamRom.Span[..InstructionRamBytes].CopyTo(state);
        Dram.Span.CopyTo(state[InstructionRamBytes..]);
        ProcessorState.Span.CopyTo(state[(InstructionRamBytes + DramBytes)..]);
        return ContextSize;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        NotifyProgramWrite();
        state[..InstructionRamBytes].CopyTo(InstructionRamRom.Span);
        state.Slice(InstructionRamBytes, DramBytes).CopyTo(Dram.Span);
        state.Slice(InstructionRamBytes + DramBytes, ProcessorStateBytes).CopyTo(ProcessorState.Span);
        RestoreProcessorState();
        return ContextSize;
    }
}
