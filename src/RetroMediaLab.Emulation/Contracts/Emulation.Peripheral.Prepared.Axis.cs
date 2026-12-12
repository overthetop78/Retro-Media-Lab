namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPreparedAxis(
    EmulationPeripheralAxisDefinition Definition,
    EmulationPeripheralAxisSource? ControllerSource,
    string? SystemPointerSource,
    string NegativeBinding,
    string PositiveBinding,
    bool Inverted);

