namespace RetroMediaLab.MediaEngine.Constants;

internal static class AtomicMediaFileSetConstants
{
    internal const int BufferSize = 64 * DataSizeConstants.BytesPerKibibyte;
    internal const string OutputRequired = "At least one output file is required.";
    internal const string UniquePathsRequired = "Output file paths must be unique.";
    internal const string OutputAlreadyExists = "An output file already exists.";
}
