namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralPreparedBinding(
    IReadOnlyList<EmulationPeripheralInputSource> Sources)
{
    public static EmulationPeripheralPreparedBinding Empty { get; }
        = new(Array.Empty<EmulationPeripheralInputSource>());

    public bool IsAssigned => Sources.Count != 0;
}

