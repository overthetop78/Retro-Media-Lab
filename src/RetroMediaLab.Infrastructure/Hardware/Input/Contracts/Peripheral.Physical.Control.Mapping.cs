namespace RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

public sealed record PeripheralPhysicalControlMapping(
    string ControlId,
    string SourceId)
{
    public string? PositionId { get; init; }

    public float Scale { get; init; } = 1f;

    public float Offset { get; init; }

    public float Minimum { get; init; } = -1f;

    public float Maximum { get; init; } = 1f;
}
