namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralSettings(
    IReadOnlyList<EmulationPeripheralPort> Ports,
    IReadOnlyList<EmulationPeripheralDefinition> Peripherals,
    EmulationPeripheralConfiguration Configuration);
