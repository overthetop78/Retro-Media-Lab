namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralConfiguration
{
    public IReadOnlyDictionary<string, string?> ConnectedPeripherals
    {
        get;
        init;
    } = new Dictionary<string, string?>(StringComparer.Ordinal);

    public IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, EmulationPeripheralBindings>>
        Bindings
    {
        get;
        init;
    } = new Dictionary<
        string,
        IReadOnlyDictionary<string, EmulationPeripheralBindings>>(
            StringComparer.Ordinal);
}
