namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public ulong Cycles => Cpu.Cycles;
    public uint ProgramCounter { get => Cpu.ProgramCounter; set => Cpu.ProgramCounter = value; }
    public uint GlobalBase { get => Cpu.GlobalBase; set => Cpu.GlobalBase = value; }
    public uint VectorBase { get => Cpu.VectorBase; set => Cpu.VectorBase = value; }
    public uint StatusRegister { get => Cpu.StatusRegister; set => Cpu.StatusRegister = value; }
    public uint ProcedureRegister { get => Cpu.ProcedureRegister; set => Cpu.ProcedureRegister = value; }
    public ulong MultiplyAccumulator { get => Cpu.MultiplyAccumulator; set => Cpu.MultiplyAccumulator = value; }
    public uint MultiplyAccumulatorHigh
    {
        get => unchecked((uint)(Cpu.MultiplyAccumulator >> (sizeof(uint) * 8)));
        set => Cpu.MultiplyAccumulator = ((ulong)value << (sizeof(uint) * 8)) |
            unchecked((uint)Cpu.MultiplyAccumulator);
    }
    public uint MultiplyAccumulatorLow
    {
        get => unchecked((uint)Cpu.MultiplyAccumulator);
        set => Cpu.MultiplyAccumulator = (Cpu.MultiplyAccumulator & ~((ulong)uint.MaxValue)) | value;
    }

    /// <summary>Architectural general register access; no register array is exposed.</summary>
    public uint this[int register]
    {
        get => ReadGeneralRegister(register);
        set => WriteGeneralRegister(register, value);
    }

    public uint ReadGeneralRegister(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Cpu.R.Length);
        return Cpu.R[index];
    }

    public void WriteGeneralRegister(int index, uint value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Cpu.R.Length);
        Cpu.R[index] = value;
    }
    public uint PollingEpoch => Cpu.PollingEpoch;
    public bool InterruptReady => Cpu.InterruptReady;
    public int DivisionInterruptPriority => _io[0xe2] >> 4;
    public bool ExecutionStopped => Cpu.ExecutionStopped;
    public bool UseDynarec { get => Cpu.UseDynarec; set => Cpu.UseDynarec = value; }
    public int CompiledBlockCacheCapacity
    {
        get => Cpu.CompiledBlockCacheCapacity;
        set => Cpu.CompiledBlockCacheCapacity = value;
    }
    public void ClearCodeCache() => Cpu.ClearCodeCache();
    public void YieldExecution() => Cpu.YieldExecution();
    public void RequestExecutionExit() => Cpu.RequestExecutionExit();
    public void Idle(int clocks) => Cpu.Idle(clocks);
    public void ReleaseExecutionResources() => Cpu.ReleaseExecutionResources();
    public void Dispose() => Cpu.Dispose();
}
