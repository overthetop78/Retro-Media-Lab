namespace RetroMediaLab.MediaEngine.Constants;

internal static class OpticalPregapDiagnostics
{
    internal const string SubchannelRangeExceedsSource = "The subchannel range exceeds its source.";
    internal const string PregapSubchannelsExceedStored = "The stored subchannel pregap exceeds the stored track pregap.";
    internal const string InvalidSubchannelLength = "Invalid subchannel destination length.";
    internal const string SubchannelFrameRequired = "96 subchannel bytes are required.";
    internal const string MdsTrackHasNoSectors = "An MDS track has no sectors.";
}
