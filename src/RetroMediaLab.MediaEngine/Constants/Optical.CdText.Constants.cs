namespace RetroMediaLab.MediaEngine.Constants;

public static class OpticalCdTextConstants
{
    public const int PackSize = 18;
    public const int HeaderSize = 4;
    public const int PayloadSize = 12;
    public const int PackWithoutChecksumSize = 16;
    public const int ChecksumSize = 2;

    public const int MaximumBlocks = 8;
    public const int MaximumPacksPerBlock = 256;
    public const int MaximumPacks =
        MaximumBlocks * MaximumPacksPerBlock;

    public const int TypeOffset = 0;
    public const int TrackOffset = 1;
    public const int SequenceOffset = 2;
    public const int PositionOffset = 3;

    public const byte TrackMask = 0x7F;
    public const byte ExtensionMask = 0x80;

    public const byte DoubleByteMask = 0x80;
    public const byte BlockMask = 0x70;
    public const int BlockShift = 4;
    public const byte CharacterPositionMask = 0x0F;

    public const byte Title = 0x80;
    public const byte Performer = 0x81;
    public const byte Songwriter = 0x82;
    public const byte Composer = 0x83;
    public const byte Arranger = 0x84;
    public const byte Message = 0x85;
    public const byte DiscIdentification = 0x86;
    public const byte Genre = 0x87;
    public const byte Toc = 0x88;
    public const byte TocAdditional = 0x89;
    public const byte UpcIsrc = 0x8E;
    public const byte SizeInformation = 0x8F;

    public const byte Latin1Encoding = 0x00;
    public const byte AsciiEncoding = 0x01;
    public const byte ShiftJisEncoding = 0x80;

    public const int MmcHeaderSize = 4;
    public const int MmcLengthFieldSize = 2;

    public const string InvalidPackLength =
        "Invalid CD-TEXT pack length.";

    public const string InvalidPackCount =
        "Invalid CD-TEXT pack count.";

    public const string InvalidMmcResponse =
        "Invalid MMC CD-TEXT response.";
    public const byte ClosedInformation = 0x8D;

    public const byte KoreanEncoding = 0x81;
    public const byte MandarinEncoding = 0x82;

    public const byte RepeatCharacter = 0x09;
    public const int MaximumCharacterPosition = 15;

    public const int SizeInformationPackCount = 3;
    public const int SizeInformationLength = 36;

    public const int FirstTrackOffset = 1;
    public const int LastTrackOffset = 2;
    public const int FlagsOffset = 3;
    public const int PackCountsOffset = 4;
    public const int LastSequencesOffset = 20;
    public const int LanguageCodesOffset = 28;
    public const int PackTypeCount = 16;

    public const int MaximumTrackNumber = OpticalSectorConstants.CdMaximumTrackNumber;
    public const int ShiftJisCodePage = 932;

    public const int MaximumMmcLength =
        MmcHeaderSize + MaximumPacks * PackSize;
    public const int FramesPerSecond = OpticalSectorConstants.CdFramesPerSecond;
    public const int SecondsPerMinute = OpticalSectorConstants.CdSecondsPerMinute;
    public const string AsciiEncodingName = "us-ascii";
}
