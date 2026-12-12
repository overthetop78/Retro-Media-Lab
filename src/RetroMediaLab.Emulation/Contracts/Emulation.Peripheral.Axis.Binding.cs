namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralAxisBinding
{
    public string? AxisBinding { get; init; }

    public bool Inverted { get; init; }
}
