namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPointerSettings
{
    public bool UseSystemPointer { get; init; } = true;

    public int SensitivityPercent { get; init; } = 100;
}
