namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const byte ScanData = 0x00;
    public const byte ScanIncludingDeleted = 0x04;
    public const byte ReadSingle = 0x12;
    public const byte ReadMultiple = 0x13;
    public const byte ReadIncludingDeletedSingle = 0x16;
    public const byte ReadIncludingDeletedMultiple = 0x17;
    public const byte WriteSingle = 0x0a;
    public const byte WriteMultiple = 0x0b;
    public const byte WriteDeletedSingle = 0x0e;
    public const byte WriteDeletedMultiple = 0x0f;
    public const byte ReadId = 0x1b;
    public const byte VerifySingle = 0x1e;
    public const byte VerifyMultiple = 0x1f;
    public const byte Format = 0x23;
    public const byte Seek = 0x29;
    public const byte DriveStatus = 0x2c;
    public const byte Specify = 0x35;
    public const byte WriteSpecial = 0x3a;
    public const byte ReadSpecial = 0x3d;
    public const byte ScanWildcard = 0xff;
    public const int SectorCountMask = 31;
    public const int SectorLengthShift = 5;
    public const int MinimumSectorSize = 128;
    public const int ScanTypeShift = 6;
    public const int ScanStepMask = 63;
    public const int CommandMask = 0x3f;
    public const int ParameterCapacity = 5;
}
