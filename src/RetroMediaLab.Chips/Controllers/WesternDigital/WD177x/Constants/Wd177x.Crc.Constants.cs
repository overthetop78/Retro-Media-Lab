namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;

internal static partial class Wd177xConstants
{
    public const int CrcBytes = 2;

    public const ushort MfmCrcInitial = 0xcdb4;
    public const ushort MfmCrcBeforeSync = 0x968b;
    public const ushort CrcInitial = 0xffff;

    public const ushort CrcHighBit = 0x8000;
    public const ushort CrcPolynomial = 0x1021;

    public const int CrcFoldShift = 4;
    public const int CrcMiddleShift = 5;
    public const int CrcUpperShift = 12;
}
