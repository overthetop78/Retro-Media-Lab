namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const byte TestAfterSpecify = 0x14;

    public const byte AbortAccepted = 0x04;

    public const byte InvalidCommand = 0x08;

    public const byte InvalidParameter = 0x0c;

    public const byte NotInitialized = 0x10;

    public const byte NotReady = 0x20;

    public const byte SeekNotComplete = 0x24;

    public const byte InSeek = 0x28;

    public const byte InvalidStepRate = 0x30;

    public const byte InvalidCylinder = 0x2c;

    public const byte WriteProtected = 0x64;

    public const byte DataError = 0x44;

    public const byte InvalidHead = 0x3c;

    public const byte DataCompareError = 0x50;

    public const byte DataOverrun = 0x38;

    public const byte Timeout = 0x58;
}
