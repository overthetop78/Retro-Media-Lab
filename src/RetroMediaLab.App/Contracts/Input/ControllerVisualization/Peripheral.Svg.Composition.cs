using System.Xml.Linq;
using Svg.Skia;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgComposition(
    XDocument Document,
    SKSvg Artwork) : IDisposable
{
    public void Dispose()
    {
        Artwork.Dispose();
    }
}
