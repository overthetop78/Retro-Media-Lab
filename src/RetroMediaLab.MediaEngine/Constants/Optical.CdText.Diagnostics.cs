namespace RetroMediaLab.MediaEngine.Constants;

public static class OpticalCdTextDiagnostics
{
    public const string InvalidCharacterData = "Invalid CD-TEXT character data.";
    public const string ShiftJisUnavailable = "Shift-JIS encoding is unavailable.";
    public const string BlockDiagnostic = "CD-TEXT block {0}: {1}";
    public const string InvalidPackChecksum = "Invalid CRC in pack {0}.";
    public const string ConflictingSequence = "Conflicting CD-TEXT sequence {0}.";
    public const string MissingSequence = "Missing CD-TEXT sequence.";
    public const string InvalidTrackRange = "Invalid CD-TEXT track range.";
    public const string SequenceCountMismatch = "CD-TEXT sequence count mismatch.";
    public const string PackCountMismatch = "CD-TEXT pack count mismatch for 0x{0:X2}.";
    public const string BlockPrefix = "CD-TEXT block {0}: ";
    public const string RawTypePreserved = "raw pack type 0x{0:X2} preserved.";
    public const string BlockTypePrefix = "CD-TEXT block {0}, ";
    public const string TypeDiagnostic = "type 0x{0:X2}: {1}";
    public const string IncompleteSizeInformation = "Incomplete CD-TEXT size information.";
    public const string InvalidSizeInformationElement = "Invalid CD-TEXT size information element.";
    public const string UnsupportedCharacterCode = "CD-TEXT character code 0x{0:X2}.";
    public const string InvalidStartingTrack = "Invalid CD-TEXT starting track.";
    public const string UnexpectedContinuation = "Unexpected CD-TEXT continuation.";
    public const string InvalidStringContinuation = "Invalid CD-TEXT string continuation.";
    public const string NonzeroPadding = "Non-zero CD-TEXT padding.";
    public const string InvalidRepeatMarker = "Invalid CD-TEXT repeat marker.";
    public const string UnterminatedString = "Unterminated CD-TEXT string.";
    public const string DuplicateField = "Duplicate CD-TEXT field.";
    public const string MissingTocHeader = "Missing CD-TEXT TOC header.";
    public const string InvalidTocTrackRange = "Invalid CD-TEXT TOC track range.";
    public const string InvalidTocTrack = "Invalid CD-TEXT TOC track.";
    public const string InvalidTocInterval = "Invalid CD-TEXT TOC playback interval.";
    public const string InvalidMsfAddress = "Invalid CD-TEXT MSF address.";
    public const string IncompleteMmcHeader = "Incomplete MMC CD-TEXT header.";
    public const string InvalidMmcLength = "Invalid MMC CD-TEXT response length.";
    public const string InvalidPackArrayLength = "Invalid CD-TEXT pack array length.";
    public const string FileTooLarge = "CD-TEXT file exceeds the maximum supported size.";
    public const string InvalidFileStructure = "Invalid CD-TEXT file structure.";
    public const string TooManyPacks = "Too many CD-TEXT packs.";
    public const string InvalidCuePlacement = "CDTEXTFILE must be declared once before FILE.";
    public const string MissingFileName = "Missing CD-TEXT file name.";
    public const string CueSelfReference = "CDTEXTFILE points to the CUE descriptor.";
    public const string CloneCdInvalidChecksum = "CloneCD cannot preserve invalid CD-TEXT checksums.";
    public const string ReaderUnsupported = "The optical reader does not support CD-TEXT acquisition.";
    public const string CatalogUnsupported = "Media catalog number acquisition is unsupported.";
    public const string IsrcUnsupported = "Track ISRC acquisition is unsupported.";
}
