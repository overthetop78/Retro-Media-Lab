using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralAxisDefinition(
    string Id,
    string DisplayResourceKey,
    EmulationInputAxisMode Mode)
{
    public string? InvariantDisplayValue { get; init; }

    public string? NegativeCommandId { get; init; }

    public string? PositiveCommandId { get; init; }

    public string? DefaultAxisBinding { get; init; }

    public bool SupportsInversion { get; init; } = true;
}
