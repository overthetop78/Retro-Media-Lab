namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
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

        _registers[CddStatus4Register].Word = CddStatus4ResetValue;
        _registers[CddCommand0Register].Word = PeripheralResetWord;
        _registers[CddCommand1Register].Word = PeripheralResetWord;
        _registers[CddCommand2Register].Word = PeripheralResetWord;
        _registers[CddCommand3Register].Word = PeripheralResetWord;
        _registers[CddCommand4Register].Word = PeripheralResetWord;

        _registers[CdcRegisterData].Low = CdcRegisterDataResetValue;

        Timer = 0;
        Stopwatch = currentCycle;
        PendingInterrupts = 0;
    }
}
