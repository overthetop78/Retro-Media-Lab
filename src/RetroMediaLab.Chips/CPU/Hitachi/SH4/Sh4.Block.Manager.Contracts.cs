namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed class Sh4RuntimeBlockInfo
{
    internal uint Address { get; set; }
    internal uint VirtualAddress { get; set; }
    internal uint GuestCodeSize { get; set; }
    internal Sh4Fpscr FpuConfiguration { get; set; }
    internal uint GuestCycles { get; set; }
    internal float TimingClockMegahertz { get; set; }
    internal uint IssueState;
    internal uint CyclesBeforeLast { get; set; }
#if RML_DYNAREC_COUNTERS
    internal bool ObserveBoundary { get; init; }
#endif
    internal bool EndsAtDeadline { get; init; }

    internal uint ScaleCycles(uint cycles) => (uint)MathF.Round(
        cycles * Sh4CompilationConstants.NominalClockMegahertz / Math.Max(1f, TimingClockMegahertz),
        MidpointRounding.AwayFromZero);
    internal Dictionary<int, (uint Cycles, uint IssueState)> InstructionTimingBefore { get; } = [];
    internal uint GuestOpcodes { get; set; }
    internal bool HasFpuOperation { get; set; }
    internal uint BranchAddress { get; set; }
    internal uint NextAddress { get; set; }
    internal Sh4BlockEndType BlockType { get; set; }
    internal bool HasConditionalJump { get; set; }
    internal bool ReadOnly { get; set; }
    internal List<Sh4ShilOpcode> Opcodes { get; } = [];
}
