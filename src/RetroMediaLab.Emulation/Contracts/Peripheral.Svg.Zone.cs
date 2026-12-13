namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralSvgZone
{
    public IReadOnlyList<string> ElementIds
        { get; init; } = [];

    public IReadOnlyList<string> HighlightElementIds
        { get; init; } = [];

    public IReadOnlyList<string> HitTestElementIds
        { get; init; } = [];

    public IReadOnlyList<string> AnimatedElementIds
        { get; init; } = [];

}
