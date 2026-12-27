namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const int MinimumRecordBytes = 256;

    public const byte SectorLengthMask = 7;

    public const byte SectorLength256 = 1;

    public const byte MaximumSectorLength = 5;

    public const byte DmaTransfer = 0x80;

    public const byte DmaBurst = 0x40;
}
