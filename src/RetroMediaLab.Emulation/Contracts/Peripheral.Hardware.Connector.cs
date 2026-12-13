using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralHardwareConnector(
    string Id,
    PeripheralName Name,
    string ConnectorId,
    PeripheralDirection Direction)
{
    public IReadOnlyList<string> ProtocolIds
        { get; init; } = [];

    public bool? SupportsHotSwap { get; init; }

    public IReadOnlyList<PeripheralSvgZone>
        SvgZones { get; init; } = [];
}
