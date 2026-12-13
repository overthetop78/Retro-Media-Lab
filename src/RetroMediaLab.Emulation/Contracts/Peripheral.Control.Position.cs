namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralControlPosition(
    string Id,
    PeripheralName Name)
{
    public double? Value { get; init; }

    public bool IsNeutral { get; init; }

    public IReadOnlyList<PeripheralSvgZone>
        SvgZones { get; init; } = [];
}
