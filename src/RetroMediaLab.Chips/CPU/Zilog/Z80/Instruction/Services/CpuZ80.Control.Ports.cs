namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    public int ProgramCounterWord => _state.pc.Word;
    public int StackPointerWord { get => _state.sp.Word; set => _state.sp.Word = value; }
    public int HlWord { get => _state.hl.Word; set => _state.hl.Word = value; }
    public int RefreshCounter { get => _state.r; set => _state.r = value; }
    public int IrqLineState { get => _state.irq_state; set => _state.irq_state = value; }
}
