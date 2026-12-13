using static RetroMediaLab.App.Constants.Input
    .ControllerVisualization.PeripheralSvgConstants;

using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralArtworkPreviewService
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

        if (svg is not null)
        {
            var artwork =
                PeripheralSvgRenderer.Render(
                    svg,
                    width,
                    height);

            if (artwork is not null)
                return artwork;
        }

        return PeripheralArtworkResolver.TryGetBitmap(
                peripheralId,
                out var profile)

            ? profile?.Artwork

            : null;
    }
}
