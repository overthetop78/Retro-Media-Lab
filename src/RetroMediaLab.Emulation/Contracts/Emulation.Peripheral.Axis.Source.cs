namespace RetroMediaLab.Emulation.Contracts;

public readonly record struct EmulationPeripheralAxisSource(
    string DeviceId,
    string NegativeSource,
    string PositiveSource)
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
