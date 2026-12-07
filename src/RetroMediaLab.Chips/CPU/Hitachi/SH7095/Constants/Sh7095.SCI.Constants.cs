namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int SerialStatusRegister = 4;
    public const int SerialControlRegister = 2, SerialReceiveRegister = 5;
    public const byte SerialReceiveEnable = 0x10, SerialReceiveFull = 0x40, SerialOverrun = 0x20, SerialErrors = 0x38;
}
