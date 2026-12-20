namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const int UnitMaskFirstBit = 1;

    public const int DriveParameterLength = 2;

    public const int DriveResultLength = 6;

    public const int DriveResultSelection = 2;

    public const int DriveResultSignals = 4;

    public const byte DriveReady = 0x80;

    public const byte DriveSeekComplete = 0x40;

    public const byte TrackZero = 0x20;

    public const int MaximumCylinders = 1024;

    public const int MaximumHeads = 8;

    public const int MaximumSectors = 255;
}
