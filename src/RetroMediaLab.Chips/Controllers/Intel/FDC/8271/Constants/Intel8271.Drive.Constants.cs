namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const byte OutputWriteEnable = 0x01;
    public const byte OutputStep = 0x02;
    public const byte OutputDirection = 0x04;
    public const byte OutputLoadHead = 0x08;
    public const byte OutputLowCurrent = 0x10;
    public const byte InputTrackZero = 0x02;
    public const byte InputReady0 = 0x04;
    public const byte InputWriteProtect = 0x08;
    public const byte InputIndex = 0x10;
    public const byte InputFault = 0x20;
    public const byte InputReady1 = 0x40;
    public const int LowCurrentTrack = 43;
    public const int MaximumRecalibrateSteps = 255;
    public const int Drive0Select = 0x40;
    public const int Drive1Select = 0x80;
    public const int OptionalOutput = 0x20;
    public const int DriveSelectMask = 0xc0;
    public const int DriveCount = 2;
    public const int BadTracksPerDrive = 2;
}
