namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed class Sh4RuntimeBlockInfo
{
    internal uint Address { get; set; }
    internal uint VirtualAddress { get; set; }
    internal uint GuestCodeSize { get; set; }
    internal Sh4Fpscr FpuConfiguration { get; set; }
    internal uint GuestCycles { get; set; }
    internal float TimingClockMegahertz { get; set; }
    internal Dictionary<int, uint> InstructionCyclesBefore { get; } = [];
    internal uint GuestOpcodes { get; set; }
    internal bool HasFpuOperation { get; set; }
    internal uint BranchAddress { get; set; }
    internal uint NextAddress { get; set; }
    internal Sh4BlockEndType BlockType { get; set; }
    internal bool HasConditionalJump { get; set; }
    internal bool ReadOnly { get; set; }
    internal List<Sh4ShilOpcode> Opcodes { get; } = [];
}
