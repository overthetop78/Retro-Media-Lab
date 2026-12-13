using System.IO;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgLayoutResolver
{
    private static readonly string RootDirectory =
        Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                PeripheralHardwareConstants.SvgDirectory));

    internal static PeripheralSvgLayout? Resolve(
        string? peripheralId)
    {
        if (string.IsNullOrWhiteSpace(peripheralId))
            return null;

        var visited = new HashSet<string>(
            StringComparer.Ordinal);

        while (visited.Add(peripheralId)
            && PeripheralHardwareCatalog.TryGet(
                peripheralId,
                out var definition))
        {
            var path = ResolvePath(
                definition.SvgResourcePath);

            if (path is not null)
            {
                return new PeripheralSvgLayout(
                    definition,
                    path);
            }

            if (string.IsNullOrWhiteSpace(
                    definition.LayoutId))
            {
                return null;
            }

            peripheralId = definition.LayoutId;
        }

        return null;
    }

    private static string? ResolvePath(
        string? resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
            return null;

        var path = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                resourcePath));

        if (!path.StartsWith(
                RootDirectory
                    + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!string.Equals(
                Path.GetExtension(path),
                PeripheralHardwareConstants.SvgExtension,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return File.Exists(path)
            ? path
            : null;
    }

    internal static bool IsAvailable(
        string? peripheralId)
    {
        return Resolve(peripheralId) is not null;
    }
}
