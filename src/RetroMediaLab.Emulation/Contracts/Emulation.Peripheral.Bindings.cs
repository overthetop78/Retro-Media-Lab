using System.Collections.Frozen;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralBindings
{
    public IReadOnlyDictionary<string, string> InputBindings
    {
        get;
        init;
    } = FrozenDictionary<string, string>.Empty;

    public IReadOnlyDictionary<string, EmulationControllerOutputBinding>
        OutputBindings
    {
        get;
        init;
    } = FrozenDictionary<
        string,
        EmulationControllerOutputBinding>.Empty;

    public IReadOnlyDictionary<string, EmulationPeripheralAxisBinding>
        AxisBindings
    {
        get;
        init;
    } = FrozenDictionary<
        string,
        EmulationPeripheralAxisBinding>.Empty;

    public EmulationPeripheralPointerSettings?
        PointerSettings { get; init; }
}
