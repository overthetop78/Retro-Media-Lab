using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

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

    internal static bool TryGetBitmap(string? peripheralId, out ControllerArtworkProfile? profile)
    {
        profile = null;
        if (string.IsNullOrWhiteSpace(peripheralId))
            return false;

        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (!string.IsNullOrWhiteSpace(peripheralId) && visited.Add(peripheralId))
        {
            if (ControllerArtworkCatalog.TryGetProfile(peripheralId, out var result))
            {
                profile = result;
                return true;
            }

            if (!PeripheralHardwareCatalog.TryGet(peripheralId, out var definition))
                return false;

            peripheralId = definition.LayoutId;
        }

        return false;
    }
}
