using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralHardwareConnector(
    string Id,
    EmulationPeripheralName Name,
    string ConnectorId,
    EmulationPeripheralDirection Direction)
{
    public IReadOnlyList<string> ProtocolIds
        { get; init; } = [];

    public bool? SupportsHotSwap { get; init; }

    public IReadOnlyList<EmulationPeripheralSvgZone>
        SvgZones { get; init; } = [];
}
