namespace RetroMediaLab.Infrastructure.Hardware.Media;

internal static class WindowsOpticalScsiConstants
{
    internal const byte ReadCd = 0xBE;
    internal const byte AudioSectorType = 0x04;
    internal const byte AudioUserData = 0x10;
    internal const byte DataSectorComponents = 0xF8;
    internal const byte RawPwSubchannels = 0x01;
    internal const int LbaOffset = 2;
    internal const string IncompleteCdFrameTransfer =
        "The drive returned an incomplete CD frame transfer at LBA {0}.";
    public const byte ReadToc = 0x43;

    public const byte FullTocFormat = 0x02;

    internal const byte MsfAddressing = 0x02;
    internal const int TocHeaderSize = 4;
    internal const int TocLengthFieldSize = 2;
    internal const string InvalidFullToc = "The drive returned an invalid full table of contents.";
    internal const string FullTocChanged = "The full table of contents changed during reading.";

    public const int TocAllocationLengthOffset = 7;

public const byte CdTextTocFormat = 0x05;
public const byte GetConfiguration = 0x46;
public const byte RequestSingleFeature = 0x02;
public const ushort CdReadFeature = 0x001E;
public const int ConfigurationHeaderSize = 8;
public const int CdReadFeatureSize = 8;
public const int FeatureCodeOffset = 8;
public const int FeatureAdditionalLengthOffset = 11;
public const int FeatureDataOffset = 12;
public const byte CdTextSupportedMask = 0x01;
public const byte ReadSubchannel = 0x42;
public const byte SubchannelQ = 0x40;
public const byte MediaCatalogFormat = 0x02;
public const byte TrackIsrcFormat = 0x03;
public const int SubchannelIdentifierResponseSize = 24;
public const int SubchannelHeaderSize = 4;
public const int SubchannelFormatOffset = 4;
public const int SubchannelTrackOffset = 6;
public const int SubchannelValidOffset = 8;
public const int SubchannelIdentifierOffset = 9;
public const byte SubchannelIdentifierValidMask = 0x80;
public const int MediaCatalogNumberLength = 13;
public const int IsrcLength = 12;
    internal const string IncompleteConfiguration = "Incomplete MMC configuration response.";
    internal const string InvalidCdReadFeature = "Invalid MMC CD Read feature descriptor.";
    internal const string IncompleteCdTextHeader = "Incomplete MMC CD-TEXT header.";
    internal const string InvalidCdTextLength = "Invalid MMC CD-TEXT length.";
    internal const string CdTextChanged = "CD-TEXT data changed or was incompletely transferred.";
    internal const string InvalidSubchannelIdentifier = "Invalid MMC subchannel identifier response.";
    internal const string WrongTrackIsrc = "The drive returned an ISRC for another track.";
    internal const string InvalidIdentifierEncoding = "Invalid MMC identifier encoding.";
    internal const string CdTextUnsupported = "The optical reader does not support CD-TEXT acquisition.";
}
