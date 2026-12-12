namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralControlPosition(
    string Id,
    EmulationPeripheralName Name)
{
    public double? Value { get; init; }

    public bool IsNeutral { get; init; }

    public IReadOnlyList<EmulationPeripheralSvgZone>
        SvgZones { get; init; } = [];
}
