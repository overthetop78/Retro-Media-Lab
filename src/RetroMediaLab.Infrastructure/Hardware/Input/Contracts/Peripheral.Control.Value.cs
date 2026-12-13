namespace RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

public readonly record struct PeripheralControlValue(
    string ControlId,
    string? PositionId,
    float Value);
