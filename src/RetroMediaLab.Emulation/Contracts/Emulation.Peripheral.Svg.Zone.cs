namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralSvgZone
{
    public IReadOnlyList<string> ElementIds
        { get; init; } = [];

    public IReadOnlyList<string> HighlightElementIds
        { get; init; } = [];

    public IReadOnlyList<string> HitTestElementIds
        { get; init; } = [];

    public IReadOnlyList<string> AnimatedElementIds
        { get; init; } = [];

    public string? GeometryPath { get; init; }

    public double? X { get; init; }

    public double? Y { get; init; }

    public double? Width { get; init; }

    public double? Height { get; init; }
}
