using System.IO;
using SkiaSharp;
using Svg.Skia;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgLoader
{
    internal static SKSvg? Load(string? peripheralId)
    {
        var path =
            PeripheralSvgResourceResolver.Resolve(
                peripheralId);

        if (path is null)
            return null;

        var svg = new SKSvg();

        try
        {
            using var stream = File.OpenRead(path);

            svg.Load(stream);

            if (svg.Picture is not null)
                return svg;

            svg.Dispose();

            return null;
        }
        catch
        {
            svg.Dispose();
            throw;
        }
    }
}
