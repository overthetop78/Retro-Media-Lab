using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalCdTextDiagnostic(
    OpticalCdTextDiagnosticCode Code,
    IReadOnlyList<object> Arguments)
{
    public int? BlockNumber { get; init; }
    public byte? PackType { get; init; }
}
