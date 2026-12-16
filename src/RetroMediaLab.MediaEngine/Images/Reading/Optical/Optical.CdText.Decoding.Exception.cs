using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

internal sealed class OpticalCdTextDecodingException(
    OpticalCdTextDiagnosticCode code,
    params object[] arguments) : Exception(code.ToString())
{
    internal OpticalCdTextDiagnostic Diagnostic { get; } =
        new(code, Array.AsReadOnly(arguments));
}
