namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalCdTextInterval(
    int TrackNumber,
    int Priority,
    int IntervalCount,
    int StartAbsoluteFrame,
    int EndAbsoluteFrame);
