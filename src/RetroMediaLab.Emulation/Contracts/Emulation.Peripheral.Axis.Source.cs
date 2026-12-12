namespace RetroMediaLab.Emulation.Contracts;

public readonly record struct EmulationPeripheralAxisSource(
    string DeviceId,
    string NegativeSource,
    string PositiveSource);

