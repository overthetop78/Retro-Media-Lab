using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralControlDefinition(
    string Id,
    PeripheralName Name,
    PeripheralControlKind Kind)
{
    public PeripheralAxisRange AxisRange
        { get; init; }

    public double? Minimum { get; init; }

    public double? Maximum { get; init; }

    public double? Neutral { get; init; }

    public double? Resolution { get; init; }

    public string? Unit { get; init; }

    public string? GroupId { get; init; }

    public string? NegativeDirectionId { get; init; }

    public string? PositiveDirectionId { get; init; }

    public bool IsPressureSensitive { get; init; }

    public bool SupportsMultipleContacts { get; init; }

    public int? MaximumContacts { get; init; }

    public IReadOnlyList<PeripheralControlPosition>
        Positions { get; init; } = [];

    public IReadOnlyList<PeripheralSvgZone>
        SvgZones { get; init; } = [];
}
