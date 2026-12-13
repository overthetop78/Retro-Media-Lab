using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralSvgAnimation(
    string ElementId,
    PeripheralSvgAnimationKind Kind)
{
    public double Minimum { get; init; }

    public double Maximum { get; init; } = 1d;

    public double OriginX { get; init; }

    public double OriginY { get; init; }

    public bool IsBipolar { get; init; }
}
