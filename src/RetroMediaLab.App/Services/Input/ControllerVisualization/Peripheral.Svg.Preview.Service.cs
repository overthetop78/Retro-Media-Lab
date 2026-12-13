using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgPreviewService
{
    internal static ImageSource? Create(
        string? peripheralId,
        int width = PreviewWidth,
        int height = PreviewHeight)
    {
        var layout =
            PeripheralSvgLayoutResolver.Resolve(
                peripheralId);

        using var svg =
            PeripheralSvgLoader.Load(layout);

        return svg is null
            ? null
            : PeripheralSvgRenderer.Render(
                svg,
                width,
                height);
    }
}
