using System.Windows.Media;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgCommandGeometry(
    string CommandId,
    string ControlId,
    string? PositionId,
    IReadOnlyList<Geometry> HitTestGeometries,
    IReadOnlyList<Geometry> HighlightGeometries,
    IReadOnlyList<PeripheralSvgAnimationGeometry> Animations)
{
    internal bool SuppressActiveHighlight { get; init; }
}
