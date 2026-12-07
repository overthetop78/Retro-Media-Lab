namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants;

public static partial class AtaConstants
{
    public const int HeadMask = 0x0f;
    public const int DriveSelect = 0x10;
    public const int LbaMode = 0x40;
    public const int LbaCylinderLowShift = 8;
    public const int LbaCylinderHighShift = 16;
    public const int LbaHeadShift = 24;
    public const long MaximumSectors = 1L << 28;
    public const int MaximumCylinders = 65535;
    public const int MaximumHeads = 16;
    public const int MaximumSectorsPerTrack = 255;
}
