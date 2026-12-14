using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.Sega.Maple;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal interface IDreamcastNetplaySession
{
    bool Active { get; }
    void GetInput(MapleInputState[] input);
    bool NextFrame();
    void EndOfFrame();
}

internal static class Ggpo
{
    private static Action<MapleInputState[]>? _updateLocalInput;
    private static IDreamcastNetplaySession? _session;

    internal static void Bind(Action<MapleInputState[]>? updateLocalInput, IDreamcastNetplaySession? session)
    {
        _updateLocalInput = updateLocalInput;
        _session = session;
    }

    public static bool Active() => _session is { Active: true };

    internal static void GetInput(MapleInputState[] input)
    {
        if (_session is { Active: true } session)
            session.GetInput(input);
        else
            _updateLocalInput?.Invoke(input);
    }

    public static bool NextFrame() => _session is not { Active: true } session || session.NextFrame();

    public static void EndOfFrame()
    {
        if (_session is { Active: true } session)
            session.EndOfFrame();
    }
}
