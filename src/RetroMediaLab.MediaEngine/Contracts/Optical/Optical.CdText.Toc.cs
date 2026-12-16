namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalCdTextToc(
    int FirstTrack,
    int LastTrack,
    int LeadOutAbsoluteFrame,
    IReadOnlyDictionary<int, int> TrackAbsoluteFrames);
