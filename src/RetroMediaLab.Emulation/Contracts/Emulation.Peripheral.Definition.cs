using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralDefinition(
    string Id,
    string DisplayResourceKey,
    IReadOnlyList<InputBindingDefinition> InputDefinitions)
{
    public string? InvariantDisplayValue { get; init; }

    public EmulationControllerCategory Category { get; init; }

    public EmulationPeripheralDirection Direction { get; init; }
        = EmulationPeripheralDirection.Input;

    public bool IsSupportedByEmulator { get; init; } = true;

    public IReadOnlyList<EmulationControllerOutputDefinition>
        OutputDefinitions { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralAxisDefinition>
        AxisDefinitions { get; init; } = [];

    public EmulationPeripheralPointerSettings?
        DefaultPointerSettings { get; init; }

    public string? VisualId { get; init; }

    public IReadOnlyList<EmulationPeripheralPort>
        ChildPorts { get; init; } = [];
}
