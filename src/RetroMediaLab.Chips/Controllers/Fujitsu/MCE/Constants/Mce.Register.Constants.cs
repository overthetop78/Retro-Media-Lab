namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private const int ResetRegister = 0;
    private const int MemoryControlRegister = 1;
    private const int CdcControlRegister = 2;
    private const int StopwatchRegister = 6;
    private const int TransferAddressRegister = 0x0a >> 1;
    private const int SubRegisterStart = 0x30 >> 1;
    private const ushort ResetControlValue = 2;
    private const ushort MemoryResetValue = 1;
    private const int RegisterCount = 0x100;
    private const int PriorityRegister = 1;
    private const int PriorityRegisterShift = 3;
}
