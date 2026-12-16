namespace RetroMediaLab.MediaEngine.Constants;

internal static class OpticalCdTextDiagnostics
{
    internal const string IncompleteMmcHeader = "Incomplete MMC CD-TEXT header.";
    internal const string InvalidMmcLength = "Invalid MMC CD-TEXT response length.";
    internal const string InvalidPackArrayLength = "Invalid CD-TEXT pack array length.";
    internal const string FileTooLarge = "CD-TEXT file exceeds the maximum supported size.";
    internal const string InvalidFileStructure = "Invalid CD-TEXT file structure.";
    internal const string TooManyPacks = "Too many CD-TEXT packs.";
    internal const string InvalidCuePlacement = "CDTEXTFILE must be declared once before FILE.";
    internal const string MissingFileName = "Missing CD-TEXT file name.";
    internal const string CueSelfReference = "CDTEXTFILE points to the CUE descriptor.";
    internal const string ReaderUnsupported = "The optical reader does not support CD-TEXT acquisition.";
    internal const string CatalogUnsupported = "Media catalog number acquisition is unsupported.";
    internal const string IsrcUnsupported = "Track ISRC acquisition is unsupported.";
}
