namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralBindingConflict(
    EmulationPeripheralBindingConflictKind Kind,
    EmulationPeripheralBindingTarget Target,
    string Binding,
    EmulationPeripheralBindingTarget? OtherTarget = null,
    string? ReservedBinding = null);

