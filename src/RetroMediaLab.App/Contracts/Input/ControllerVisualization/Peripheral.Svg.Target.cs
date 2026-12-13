namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal readonly record struct PeripheralSvgTarget(
    string CommandId,
    string ControlId,
    string? PositionId);
