

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const byte CommandMask = 0x1f;
    public const byte MultiTrack = 0x80;
    public const byte Mfm = 0x40;
    public const byte SkipDeleted = 0x20;
    public const byte VersionB = 0x90;
    public const byte Version72065B = VersionB;
    public const byte ScanNotSatisfied = 0x04;
    public const byte ScanEqualHit = 0x08;
    public const byte ScanMask = 0xff;
    public const byte FirstSectorNumber = 1;
    public const int CommandBytes = 9;
    public const int SpecifyCommandBytes = 3;
    public const int SingleCommandBytes = 1;
    public const int SpecifyRatesParameter = 1;
    public const int SpecifyLoadParameter = 2;
    public const int SeekCylinderParameter = 2;
    public const int ResultBytes = 7;
    public const int UnitParameter = 1;
    public const int CylinderParameter = 2;
    public const int HeadParameter = 3;
    public const int RecordParameter = 4;
    public const int SizeParameter = 5;
    public const int EndParameter = 6;
    public const int LengthParameter = 8;
    public const int MinimumSectorBytes = 128;
    public const int MaximumSizeCode = 7;
    public const int MaximumSectorNumber = 255;
}
