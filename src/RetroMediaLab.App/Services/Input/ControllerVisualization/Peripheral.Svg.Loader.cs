using System.IO;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using Svg.Skia;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgLoader
{
    internal static SKSvg? Load(
        PeripheralSvgLayout? layout)
    {
        if (layout is null)
            return null;

        var svg = new SKSvg();

        try
        {
            using var stream =
                File.OpenRead(layout.ResourcePath);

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
