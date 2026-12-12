namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralResolvedPort(
    EmulationPeripheralPort Port,
    IReadOnlyList<EmulationPeripheralDefinition> CompatiblePeripherals,
    string? SelectedPeripheralId,
    EmulationPeripheralDefinition? SelectedPeripheral,
    EmulationPeripheralBindings Bindings);

