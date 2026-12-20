

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const int SyncFmBytes = 6;
    public const int SyncMfmBytes = 12;
    public const int EncodedCellsPerByte = 16;
    public const int ClockLaneMask = 0xaaaa;
    public const int DataLaneMask = 0x5555;
    public const int PairMergeMask = 0x3333;
    public const int NibbleMergeMask = 0x0f0f;
    public const ushort MfmA1Word = 0x4489;
    public const ushort MfmC2Word = 0x5224;
    public const ushort MfmZeroWord = 0xaaaa;
    public const int MfmSyncWords = 3;
    public const byte SyncA1 = 0xa1;
    public const byte SyncC2 = 0xc2;
    public const byte IdAddressMark = 0xfe;
    public const byte DataAddressMark = 0xfb;
    public const byte DeletedAddressMark = 0xf8;
    public const byte IndexAddressMark = 0xfc;
    public const ushort FmAddressClockLane = 0xa02a;
    public const ushort FmIndexClockLane = 0xa22a;
    public const byte FmOrdinaryClock = 0xff;
    public const byte FmAddressClock = 0xc7;
    public const byte FmIndexClock = 0xd7;
    public const int RawClockBit = 2;
    public const int CellsPerDataBit = 2;
    public const int PrecompensationCloseCells = 2;
    public const int PrecompensationLookaheadCells = 4;
}
