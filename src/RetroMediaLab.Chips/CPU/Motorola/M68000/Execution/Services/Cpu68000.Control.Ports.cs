namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    public int Cycles { get => _state.cycles; set => _state.cycles = value; }
    public int RefreshDeadline { get => _state.refresh_cycles; set => _state.refresh_cycles = value; }
    public uint RunDeadline { get => _state.cycle_end; set => _state.cycle_end = value; }
    public uint ProgramCounter => _state.pc;
    public uint SuspensionMask { get => _state.stopped; set => _state.stopped = value; }
    public uint AddressErrorControl { get => _state.aerr_enabled; set => _state.aerr_enabled = value; }
    public uint PollingProgramCounter { get => _state.poll_pc; set => _state.poll_pc = value; }
    public uint PollingDeadline { get => _state.poll_cycle; set => _state.poll_cycle = value; }
    public uint PollingFlags { get => _state.poll_detected; set => _state.poll_detected = value; }
    public uint InterruptLevel => _state.int_level >> 8;

    public void ClearExecutionState() => _state = default;
}
