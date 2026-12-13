using RetroMediaLab.Emulation.Contracts;
namespace RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

public sealed record PeripheralHardwareMatch(
    PeripheralHardwareDefinition Definition,
    bool IsExactModelMatch);
