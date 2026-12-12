namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPreparedAxis(
    EmulationPeripheralAxisDefinition Definition,
    EmulationPeripheralAxisSource? ControllerSource,
    string? SystemPointerSource,
    string NegativeBinding,
    string PositiveBinding,
    bool Inverted)
{
    public EmulationPeripheralPreparedBinding NegativeInput
    {
        get;
        init;
    } = EmulationPeripheralPreparedBinding.Empty;

    public EmulationPeripheralPreparedBinding PositiveInput
    {
        get;
        init;
    } = EmulationPeripheralPreparedBinding.Empty;
}

