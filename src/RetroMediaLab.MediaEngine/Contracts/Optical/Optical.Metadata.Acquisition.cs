using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalMetadataAcquisition(
    string Kind,
    int? TrackNumber,
    OpticalMetadataAcquisitionState State,
    string? Diagnostic = null);
