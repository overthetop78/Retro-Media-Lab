namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int RefreshControlRegister = 0x1f3;
    public const int RefreshCounterRegister = 0x1f7;
    public const int RefreshConstantRegister = 0x1fb;
    public const byte RefreshCompareFlag = 0x80;
    public const byte RefreshInterruptEnable = 0x40;
    public const byte RefreshClockMask = 0x38;
    public const int RefreshRemainderOffset = 6204;
}
