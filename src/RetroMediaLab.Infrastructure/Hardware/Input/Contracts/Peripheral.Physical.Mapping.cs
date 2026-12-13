namespace RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

public sealed record PeripheralPhysicalMapping(
    string PeripheralId,
    string BackendId)
{
    public string? InterfaceId { get; init; }

    public IReadOnlyList<PeripheralPhysicalControlMapping>
        Controls
    { get; init; } = [];
}
