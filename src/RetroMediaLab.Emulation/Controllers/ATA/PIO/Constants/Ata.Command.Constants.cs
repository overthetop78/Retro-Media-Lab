namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants;

public static partial class AtaConstants
{
    public const int CommandGroupMask = 0xf0;
    public const byte EnableEightBit = 0x01;
    public const byte DisableEightBit = 0x81;
    public const byte PreserveSettings = 0x66;
    public const byte RevertSettings = 0xcc;
}
