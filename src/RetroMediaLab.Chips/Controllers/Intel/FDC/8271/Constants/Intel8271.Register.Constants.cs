namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const byte StepRate = 0x0d;
    public const byte SettleTime = 0x0e;
    public const byte LoadUnload = 0x0f;
    public const byte BadTrack00 = 0x10;
    public const byte BadTrack01 = 0x11;
    public const byte Track0 = 0x12;
    public const byte ScanCountLow = 0x13;
    public const byte ScanCountHigh = 0x14;
    public const byte Mode = 0x17;
    public const byte BadTrack10 = 0x18;
    public const byte BadTrack11 = 0x19;
    public const byte Track1 = 0x1a;
    public const byte DriveInput = 0x22;
    public const byte DriveOutput = 0x23;
    public const byte ScanSector = 0x06;
    public const byte ModeFixed = 0xc0;
    public const byte NonDmaMode = 0x01;
    public const byte SingleActuator = 0x02;
    public const int RegisterMask = 0x07;
    public const int SpecialRegisterMask = 0x3f;
}
