using System.Collections.Frozen;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralConfiguration
{
    public IReadOnlyDictionary<string, string?> ConnectedPeripherals
    {
        get;
        init;
    } = FrozenDictionary<string, string?>.Empty;

    public IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, EmulationPeripheralBindings>>
        Bindings
    {
        get;
        init;
    } = FrozenDictionary<
        string,
        IReadOnlyDictionary<
            string,
            EmulationPeripheralBindings>>.Empty;
}
