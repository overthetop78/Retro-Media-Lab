using System.Collections.Frozen;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal static class DiscJugglerCdiFormat
{
    public static readonly IReadOnlySet<string> Extensions =
        new[] { DiskImageFileExtensions.Cdi }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static string FormatId =>
        OpticalImageFormatIds.DiscJugglerCdi;

    public static bool CanRead => true;

    public static bool CanWrite => false;
}
