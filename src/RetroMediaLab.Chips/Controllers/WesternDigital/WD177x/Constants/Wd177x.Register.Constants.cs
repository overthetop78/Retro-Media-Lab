namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;

internal static partial class Wd177xConstants
{
    public const byte InitialSector = 1;
    public const byte RecordType = 0x20;
    public const int RegisterMask = 3;
    public const int StatusCommandRegister = 0;
    public const int TrackRegister = 1;
    public const int SectorRegister = 2;
    public const int DataRegister = 3;
    public const byte TrackZeroStatus = 4;
    public const byte IndexStatus = 2;
    public const byte SpinUpStatus = 0x20;
    public const byte Busy = 1;
    public const byte DataRequest = 2;
    public const byte LostData = 4;
    public const byte CrcError = 8;
    public const byte NotFound = 16;
    public const byte WriteProtected = 64;
    public const byte Motor = 128;
}
