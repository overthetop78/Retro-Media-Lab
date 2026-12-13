using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgInteraction(
    string ControlId,
    string? PositionId,
    IReadOnlyList<string> ElementIds,
    IReadOnlyList<string> HitTestElementIds,
    IReadOnlyList<string> HighlightElementIds,
    IReadOnlyList<PeripheralSvgAnimation> Animations);
