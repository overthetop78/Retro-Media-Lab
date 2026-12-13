using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgLayout(
    PeripheralHardwareDefinition Definition,
    string ResourcePath);
