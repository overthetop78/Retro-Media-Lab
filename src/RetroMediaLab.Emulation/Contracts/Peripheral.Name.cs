namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralName(
    string Value,
    bool IsInvariant = true);
