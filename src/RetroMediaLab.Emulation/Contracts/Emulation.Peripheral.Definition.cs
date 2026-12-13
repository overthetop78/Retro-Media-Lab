using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralDefinition(
    string Id,
    string DisplayResourceKey,
    IReadOnlyList<InputBindingDefinition> InputDefinitions)
{
    public string? InvariantDisplayValue { get; init; }

    public PeripheralHardwareCategory Category { get; init; }

    public PeripheralDirection Direction { get; init; }
        = PeripheralDirection.Input;

    public bool IsSupportedByEmulator { get; init; }
        = true;

    public IReadOnlyList<EmulationControllerOutputDefinition>
        OutputDefinitions
    { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralAxisDefinition>
        AxisDefinitions
    { get; init; } = [];

    public EmulationPeripheralPointerSettings?
        DefaultPointerSettings
    { get; init; }

    public string? VisualId { get; init; }

    public IReadOnlyList<PeripheralControlBinding>
        ControlBindings
    { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralPort>
        ChildPorts
    { get; init; } = [];
}
