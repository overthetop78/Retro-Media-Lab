namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    public int ProgramCounterWord => _executionState.Registers.pc.Word;
    public int StackPointerWord { get => _executionState.Registers.sp.Word; set => _executionState.Registers.sp.Word = value; }
    public int HlWord { get => _executionState.Registers.hl.Word; set => _executionState.Registers.hl.Word = value; }
    public int RefreshCounter { get => _executionState.Registers.r; set => _executionState.Registers.r = value; }
    public int IrqLineState { get => _executionState.Registers.irq_state; set => _executionState.Registers.irq_state = value; }
}
