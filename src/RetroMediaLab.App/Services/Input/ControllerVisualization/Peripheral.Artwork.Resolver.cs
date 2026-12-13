using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralArtworkResolver
{
    internal static bool IsAvailable(string? peripheralId)
    {
        if (string.IsNullOrWhiteSpace(peripheralId))
            return false;

        return PeripheralSvgLayoutResolver.IsAvailable(peripheralId)
            || TryGetBitmap(peripheralId, out _);
    }

    internal static bool TryGetBitmap(
        string? peripheralId,
        out ControllerArtworkProfile? profile)
    {
        profile = null;

        if (string.IsNullOrWhiteSpace(peripheralId))
            return false;

        if (!ControllerArtworkCatalog.TryGetProfile(
                peripheralId,
                out var result))
        {
            return false;
        }

        profile = result;

        return true;
    }
}
