using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal interface IDreamcastNetplaySession
{
    bool Active { get; }
    void GetInput(MapleInputState[] input);
    bool NextFrame();
    void EndOfFrame();
}

internal sealed class Ggpo
{
    private Action<MapleInputState[]>? _updateLocalInput;
    private IDreamcastNetplaySession? _session;

    internal void Bind(Action<MapleInputState[]>? updateLocalInput, IDreamcastNetplaySession? session)
    {
        _updateLocalInput = updateLocalInput;
        _session = session;
    }

    public bool Active() => _session is { Active: true };

    internal void GetInput(MapleInputState[] input)
    {
        if (_session is { Active: true } session)
            session.GetInput(input);
        else
            _updateLocalInput?.Invoke(input);
    }

    public bool NextFrame() => _session is not { Active: true } session || session.NextFrame();

    public void EndOfFrame()
    {
        if (_session is { Active: true } session)
            session.EndOfFrame();
    }
}
