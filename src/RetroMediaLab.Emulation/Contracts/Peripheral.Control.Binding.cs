namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralControlBinding(
    string ControlId,
    string CommandId)
{
    public string? PositionId { get; init; }

    public float Scale { get; init; } = 1f;
}
