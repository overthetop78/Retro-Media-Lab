namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralName(
    string Value,
    bool IsInvariant = true);
