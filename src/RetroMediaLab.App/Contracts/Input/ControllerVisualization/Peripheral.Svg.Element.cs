using System.Windows.Media;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgElement(
    string Id,
    Geometry Geometry);
