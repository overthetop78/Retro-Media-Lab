using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal readonly record struct PeripheralSvgAnimationValue(
    PeripheralSvgAnimation Animation,
    float Value);
