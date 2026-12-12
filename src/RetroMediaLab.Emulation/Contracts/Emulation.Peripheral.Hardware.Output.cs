using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralHardwareOutput(
    string Id,
    EmulationPeripheralName Name,
    EmulationPeripheralOutputKind Kind)
{
    public string? LocationId { get; init; }

    public double? Minimum { get; init; }

    public double? Maximum { get; init; }

    public int? DisplayWidth { get; init; }

    public int? DisplayHeight { get; init; }

    public IReadOnlyList<string> RelatedControlIds
        { get; init; } = [];

    public IReadOnlyList<string> SupportedEffectIds
        { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralSvgZone>
        SvgZones { get; init; } = [];
}
