namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralControlBinding(
    string ControlId,
    string CommandId)
{
    public string? PositionId { get; init; }
}
