using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal interface ISaturnBiosCpu
{
    uint this[int register] { get; set; }
    uint PC { get; set; }
    uint PR { get; set; }
    uint GBR { get; set; }
    uint VBR { get; set; }
    uint StatusRegister { get; set; }
    uint MultiplyAccumulatorHigh { get; set; }
    uint MultiplyAccumulatorLow { get; set; }
    void AddCycles(int cycles);
}

internal readonly struct SaturnChipBiosCpu(Sh7095 chip) : ISaturnBiosCpu
{
    public uint this[int register] { get => chip[register]; set => chip[register] = value; }
    public uint PC { get => chip.ProgramCounter; set => chip.ProgramCounter = value; }
    public uint PR { get => chip.ProcedureRegister; set => chip.ProcedureRegister = value; }
    public uint GBR { get => chip.GlobalBase; set => chip.GlobalBase = value; }
    public uint VBR { get => chip.VectorBase; set => chip.VectorBase = value; }
    public uint StatusRegister { get => chip.StatusRegister; set => chip.StatusRegister = value; }
    public uint MultiplyAccumulatorHigh { get => chip.MultiplyAccumulatorHigh; set => chip.MultiplyAccumulatorHigh = value; }
    public uint MultiplyAccumulatorLow { get => chip.MultiplyAccumulatorLow; set => chip.MultiplyAccumulatorLow = value; }
    public void AddCycles(int cycles) => chip.Idle(cycles);
}
