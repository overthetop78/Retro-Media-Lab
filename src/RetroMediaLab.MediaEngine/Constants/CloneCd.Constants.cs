namespace RetroMediaLab.MediaEngine.Constants;

/// <summary>Invariant CloneCD descriptor names and sector dimensions used by the supported reader.</summary>
public static class CloneCdConstants
{
    public const string HeaderSection = "CloneCD";
    public const string DiscSection = "Disc";
    public const string SessionSectionPrefix = "Session ";
    public const string EntrySectionPrefix = "Entry ";
    public const string TrackSectionPrefix = "TRACK ";
    public const string VersionKey = "Version";
    public const string SessionsKey = "Sessions";
    public const string TocEntriesKey = "TocEntries";
    public const string SessionKey = "Session";
    public const string PointKey = "Point";
    public const string ControlKey = "Control";
    public const string AdrKey = "ADR";
    public const string TrackNumberKey = "TrackNo";
    public const string AbsoluteSectorKey = "PLBA";
    public const string AbsoluteMinuteKey = "AMin";
    public const string AbsoluteSecondKey = "ASec";
    public const string AbsoluteFrameKey = "AFrame";
    public const string AbsoluteLbaKey = "ALBA";
    public const string ZeroKey = "Zero";
    public const string PointMinuteKey = "PMin";
    public const string PointSecondKey = "PSec";
    public const string PointFrameKey = "PFrame";
    public const string ModeKey = "MODE";
    public const string IsrcKey = "ISRC";
    public const string FlagsKey = "FLAGS";
    public const string IndexKeyPrefix = "INDEX ";
    public const int MinimumVersion = 2;
    public const int MaximumVersion = 3;
    public const int RawSectorSize = OpticalSectorConstants.RawSectorSize;
    public const int SubchannelSize = OpticalSectorConstants.SubchannelSize;
    public const string DataTracksScrambledKey = "DataTracksScrambled";
    public const string CdTextLengthKey = "CDTextLength";
    public const string PregapModeKey = "PreGapMode";
    public const string PregapSubchannelKey = "PreGapSubC";

    public const int FirstTrackPoint = 0xA0;
    public const int LastTrackPoint = 0xA1;
    public const int LeadOutPoint = 0xA2;

    public const int AudioMode = 0;
    public const int Mode1 = 1;
    public const int Mode2 = 2;

    public const string UnsupportedTrackMode =
        "Unsupported CloneCD track mode.";

    public const string UnsupportedDestination =
        "A CloneCD acquisition requires a .ccd destination.";

    public const string InvalidSubchannelLength =
        "The drive returned an incomplete CD frame transfer.";
    public const int PregapIndex = 0;
    public const int ProgramIndex = 1;
    public const int WritableVersion = 3;
    public const string InvalidTrackBoundaries = "CloneCD track boundaries are invalid.";
    public const string InvalidRecordedRange = "CloneCD track {0} exceeds its recorded range.";
    public const string InvalidPregapPosition = "CloneCD INDEX 00 has an invalid position.";
    public const string MissingProgramIndex = "CloneCD track does not contain INDEX 1.";
    public const string UnsupportedWriteProfile = "Unsupported CloneCD descriptor write profile.";
    public const string InvalidDescriptorValue = "Invalid CloneCD descriptor value.";
    public const string InvalidTrackIndexes = "Invalid CloneCD track indexes.";
    public const string UnsupportedScrambledTracks = "Scrambled CloneCD data tracks are not yet supported.";
    public const string CdTextSection = "CDText";
    public const string CdTextEntriesKey = "Entries";
    public const string InvalidCdText = "Invalid CloneCD CD-TEXT section.";
}
