namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPreparedPort(
    string PortId,
    EmulationPeripheralDefinition Peripheral,
    IReadOnlyDictionary<string, string> InputBindings,
    IReadOnlyList<EmulationPeripheralPreparedAxis> Axes,
    EmulationPeripheralPointerSettings? PointerSettings,
    IReadOnlyDictionary<string, EmulationControllerOutputBinding>
        OutputBindings);

