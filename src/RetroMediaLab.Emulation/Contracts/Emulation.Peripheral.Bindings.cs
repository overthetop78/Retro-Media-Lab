namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralBindings
{
    public IReadOnlyDictionary<string, string> InputBindings
    {
        get;
        init;
    } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, EmulationControllerOutputBinding>
        OutputBindings
    {
        get;
        init;
    } = new Dictionary<string, EmulationControllerOutputBinding>(
        StringComparer.Ordinal);

    public IReadOnlyDictionary<string, EmulationPeripheralAxisBinding>
        AxisBindings
    {
        get;
        init;
    } = new Dictionary<string, EmulationPeripheralAxisBinding>(
        StringComparer.Ordinal);

    public EmulationPeripheralPointerSettings?
        PointerSettings { get; init; }
}
