namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal static class DiscJugglerCdiConstants
{
    public const uint Version2 = 0x80000004;
    public const uint Version3 = 0x80000005;
    public const uint Version35 = 0x80000006;

    public const int FooterSize = 8;
    public const int MaximumSessions = 99;
    public const int MaximumTracks = 99;
    public const int LeadInSectors = 150;

    public static ReadOnlySpan<byte> TrackMarker =>
    [
        0x00, 0x00, 0x01, 0x00, 0x00,
        0x00, 0xFF, 0xFF, 0xFF, 0xFF
    ];

    public static bool IsSupportedVersion(uint version) =>
        version is Version2 or Version3 or Version35;
    public const string DiscCdTextMetadataKey = "cdiDiscCdText";
    public const string TrackCdTextMetadataKey = "cdiCdText";
    public const int CdTextFieldsPerTrackBlock = 18;
    public const string TrackCdTextCountMetadataKey = "cdiCdTextCount";
    public const string ConflictingCdText = "Conflicting CDI CD-TEXT representations.";
    public const string InvalidCdTextBlockCount = "Invalid CDI CD-TEXT block count.";
    public const string IncompleteTrackCdText = "Incomplete CDI track CD-TEXT data.";
    public const string InvalidTrackCdText = "Invalid CDI track CD-TEXT metadata.";
}
