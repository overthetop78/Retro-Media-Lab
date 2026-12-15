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
        _registers[CdcHostDataRegister].Word = PeripheralResetWord;
        _registers[TransferAddressRegister].Word = PeripheralResetWord;

        _registers[CddControlRegister].Word = CddControlResetValue;

        _registers[FontColorRegister].Word = FontColorResetValue;
        _registers[FontDataRegister].Word = PeripheralResetWord;
        _registers[FontOutput0Register].Word = PeripheralResetWord;
        _registers[FontOutput1Register].Word = PeripheralResetWord;
        _registers[FontOutput2Register].Word = PeripheralResetWord;
        _registers[FontOutput3Register].Word = PeripheralResetWord;

        _registers[CdcRegisterData].Low = CdcRegisterDataResetValue;

        Timer = 0;
        Stopwatch = currentCycle;
        PendingInterrupts = 0;
    }
}
