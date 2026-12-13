namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgCommand(
    string CommandId,
    PeripheralSvgInteraction Interaction);
