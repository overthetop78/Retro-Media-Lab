using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalMetadataAcquisition(
    string Kind,
    int? TrackNumber,
    OpticalMetadataAcquisitionState State,
    string? Diagnostic = null)
{
    public string? PreservationDiagnostic { get; init; }
    public OpticalMetadataAcquisitionState? VerificationState { get; init; }
    public string? VerificationDiagnostic { get; init; }
}
