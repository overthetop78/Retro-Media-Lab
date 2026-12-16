namespace RetroMediaLab.MediaEngine.Constants;

internal static class OpticalCdAcquisitionConstants
{
    public const int FullTocHeaderSize = 4;
    public const int FullTocEntrySize = 11;

    public const int FramesPerSecond = OpticalSectorConstants.CdFramesPerSecond;
    public const int SecondsPerMinute = OpticalSectorConstants.CdSecondsPerMinute;

    public const int MaximumTrackNumber = OpticalSectorConstants.CdMaximumTrackNumber;

    public const byte DataTrackMask = 0x04;

    public const byte PositionAdr = 1;

    public const byte SectorsPerTransfer = 6;

    public const string InvalidFullToc =
        "The full CD table of contents is invalid.";

    public const string UnsupportedSessionLayout =
        "This acquisition requires one CD session beginning at LBA zero.";

    public const string DiscChanged =
        "The disc table of contents changed during acquisition.";

    public const string InvalidTrackLayout =
        "The CD track layout could not be determined.";
    public const int TocEntrySize = 8;
    public const byte LeadOut = 0xAA;

    public const int BcdNibbleBits = 4;
    public const int BcdNibbleMask = 0x0F;
    public const int BcdDecimalRadix = 10;
    public const int BcdMaximumDigit = 9;
    public const int TrackNumberOffset = 1;
    public const int IndexNumberOffset = 2;
    public const int PositionAdrMask = 0x0F;
    public const int IndexOne = 1;

    public const int TocLengthFieldSize = 2;
    public const int FirstSessionOffset = 2;
    public const int LastSessionOffset = 3;
    public const byte FirstTrackPoint = CloneCdConstants.FirstTrackPoint;
    public const byte LastTrackPoint = CloneCdConstants.LastTrackPoint;
    public const byte LeadOutPoint = CloneCdConstants.LeadOutPoint;
    public const int SessionNumber = 1;
    public const int MinimumTrackNumber = 1;
    public const int AdrShift = 4;
    public const int NibbleMask = 0x0F;
    public const int SectorModeOffset = 15;
    public const int QAbsoluteMinuteOffset = 7;
    public const int QAbsoluteSecondOffset = 8;
    public const int QAbsoluteFrameOffset = 9;
    public const string InconsistentToc = "The formatted and full CD tables of contents disagree.";
    public const string IncompleteTransfer = "Incomplete raw CD frame transfer.";
    public const string InvalidRawSector = "Invalid raw CD data sector.";
    public const string InvalidDestination = "A CloneCD acquisition requires a .ccd destination.";
    public const string InvalidRecordedIndex = "Invalid recorded CD track index.";
    public const string CdTextMetadata = "CD-TEXT";
    public const string CatalogMetadata = "MCN";
    public const string IsrcMetadata = "ISRC";
    public const string InvalidCdTextChecksum = "CD-TEXT contains invalid recorded checksums.";
    public const string CloneCdChecksumLoss = "CCD stores all 16-byte CD-TEXT packs without their original checksums; original 18-byte packs are preserved in the complementary CDT file.";
}
