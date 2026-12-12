namespace RetroMediaLab.Emulation.Contracts;

public readonly record struct EmulationPeripheralBindingTarget(
    string PortId,
    string PeripheralId,
    string CommandId,
    bool IsAxis = false);

