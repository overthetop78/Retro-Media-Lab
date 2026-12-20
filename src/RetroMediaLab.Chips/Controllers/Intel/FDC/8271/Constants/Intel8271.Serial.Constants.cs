namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const byte NormalDataMark = 0xfb;
    public const byte DeletedDataMark = 0xf8;
    public const int BitsPerByte = 8;
    public const byte IdAddressMark = 0xfe;
    public const byte IndexAddressMark = 0xfc;
    public const byte AddressMarkClocks = 0xc7;
    public const byte IndexMarkClocks = 0xd7;
    public const int FmBitsPerWord = 16;
    public const byte NormalClocks = 0xff;
    public const int SynchronizationZeroBits = 16;
    public const int CrcByteCount = 2;
    public const int SectorSearchIndexLimit = 2;
    public const int MaximumTrackRetries = 2;
}
