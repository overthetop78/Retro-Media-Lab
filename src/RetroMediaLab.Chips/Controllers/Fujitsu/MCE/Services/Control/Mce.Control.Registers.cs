namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void InitializeMemory()
    {
        Array.Clear(_programRam);
        Array.Clear(_wordRam1M);
        Array.Clear(_wordRam2M);
    }

    public void ClearHardwareRegisters()
    {
        Array.Clear(_registers);
        PendingDmna = 0;
    }

    public void ResetMemoryControl()
    {
        _registers[ResetRegister].Word = ResetControlValue;
        _registers[MemoryControlRegister].Word = MemoryResetValue;
    }

    public void ResetSubRegisters()
    {
        _registers[CdcControlRegister].Word = 0;
        _registers[StopwatchRegister].Word = 0;
        _registers.AsSpan(SubRegisterStart).Clear();
    }

    public void ResetPeripheralRegisters(int currentCycle)
    {
        unchecked
        {
            _registers[((8 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((10 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((54 >> 1))].Word = unchecked((ushort)(256));
            _registers[((64 >> 1))].Word = unchecked((ushort)(15));
            _registers[((66 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((68 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((70 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((72 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((74 >> 1))].Word = unchecked((ushort)(65535));
            _registers[((6 >> 1))].Low = unchecked((byte)(1));
            Timer = 0;
            Stopwatch = currentCycle;
            PendingInterrupts = unchecked((byte)(0));
        }
    }
}
