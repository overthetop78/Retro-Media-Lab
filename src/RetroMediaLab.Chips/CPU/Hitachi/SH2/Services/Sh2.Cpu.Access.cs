namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2Core
{
    public uint ProgramCounter { get => State.PC; set => State.PC = value; }
    public uint GlobalBase { get => State.GBR; set => State.GBR = value; }
    public uint VectorBase { get => State.VBR; set => State.VBR = value; }
    public uint ProcedureRegister { get => State.PR; set => State.PR = value; }
    public uint StatusRegister { get => State.SR.All; set => State.SR.All = value; }
    public uint MultiplyAccumulatorHigh { get => State.MACH; set => State.MACH = value; }
    public uint MultiplyAccumulatorLow { get => State.MACL; set => State.MACL = value; }

    public uint this[int register]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, State.R.Length);
            return State.R[register];
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, State.R.Length);
            State.R[register] = value;
        }
    }

    public void AddCycles(uint cycles) => State.AddCycles(cycles);
}
