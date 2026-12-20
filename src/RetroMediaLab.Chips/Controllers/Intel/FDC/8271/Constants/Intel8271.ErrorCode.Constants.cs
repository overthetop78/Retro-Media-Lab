namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const byte LateDma = 0x0a;
    public const byte ClockError = 0x08;
    public const byte IdCrc = 0x0c;
    public const byte DataCrc = 0x0e;
    public const byte NotReady = 0x10;
    public const byte WriteProtected = 0x12;
    public const byte TrackZeroNotFound = 0x14;
    public const byte WriteFault = 0x16;
    public const byte NotFound = 0x18;
    public const byte DeletedDataFound = 0x20;
    public const byte ScanEqual = 0x02;
    public const byte ScanNotEqual = 0x04;
    public const int CrcInitial = 0xffff;
    public const int CrcPolynomial = 0x1021;
}
