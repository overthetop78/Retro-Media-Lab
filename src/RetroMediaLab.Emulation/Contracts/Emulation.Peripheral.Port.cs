using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPort(
    string Id,
    string DisplayResourceKey,
    IReadOnlyList<string> CompatiblePeripheralIds)
{
    public string? InvariantDisplayValue { get; init; }

    public string? ParentPortId { get; init; }

    public string? ExtensionId { get; init; }

    public string? FixedPeripheralId { get; init; }

    public string? DefaultPeripheralId { get; init; }

    public string? ConnectorId { get; init; }

    public PeripheralDirection Direction { get; init; }
        = PeripheralDirection.Input;

    public int DisplayOrder { get; init; }

    public bool IsIntegrated { get; init; }

    public bool IsDedicated { get; init; }

    public bool SupportsHotSwap { get; init; }
}
