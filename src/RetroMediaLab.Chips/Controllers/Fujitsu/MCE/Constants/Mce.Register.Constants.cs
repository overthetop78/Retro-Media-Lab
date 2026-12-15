namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int RegisterCount = 0x100;

    private const int ResetRegister = 0x00 >> 1;
    private const int MemoryControlRegister = 0x02 >> 1;
    private const int CdcControlRegister = 0x04 >> 1;
    private const int CdcRegisterData = 0x06 >> 1;
    private const int CdcHostDataRegister = 0x08 >> 1;
    private const int TransferAddressRegister = 0x0A >> 1;
    private const int StopwatchRegister = 0x0C >> 1;
    private const int SubRegisterStart = 0x30 >> 1;
    private const int CddControlRegister = 0x36 >> 1;

    private const int FontColorRegister = 0x40 >> 1;
    private const int FontDataRegister = 0x42 >> 1;
    private const int FontOutput0Register = 0x44 >> 1;
    private const int FontOutput1Register = 0x46 >> 1;
    private const int FontOutput2Register = 0x48 >> 1;
    private const int FontOutput3Register = 0x4A >> 1;

    private const ushort ResetControlValue = 0x0002;
    private const ushort MemoryResetValue = 0x0001;
    private const ushort PeripheralResetWord = 0xFFFF;
    private const ushort CddControlResetValue = 0x0100;
    private const ushort FontColorResetValue = 0x000F;
    private const byte CdcRegisterDataResetValue = 0x01;

    private const int PriorityRegister = MemoryControlRegister;
    private const int PriorityRegisterShift = 3;
}
