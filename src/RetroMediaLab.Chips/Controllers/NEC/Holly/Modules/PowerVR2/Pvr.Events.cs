namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal enum PvrEvent
{
    Start,
    Pause,
    Resume,
    Terminate,
    LoadState,
    VBlank,
    Network,
    DiscChange,
    LocaleChange,
    Max = LocaleChange
}

internal sealed class PvrEventManager
{
    internal delegate void Callback(PvrEvent kind, object argument);

    private readonly List<(Callback Callback, object Argument)>[] _callbacks = new List<(Callback, object)>[(int)PvrEvent.Max + 1];

    internal PvrEventManager()
    {
        for (int i = 0; i < _callbacks.Length; i++)
            _callbacks[i] = [];
    }

    internal void Listen(PvrEvent kind, Callback callback, object argument)
    {
        Unlisten(kind, callback, argument);
        _callbacks[(int)kind].Add((callback, argument));
    }

    internal void Unlisten(PvrEvent kind, Callback callback, object argument)
    {
        var callbacks = _callbacks[(int)kind];
        int index = callbacks.IndexOf((callback, argument));
        if (index >= 0)
            callbacks.RemoveAt(index);
    }

    internal void Broadcast(PvrEvent kind)
    {
        foreach ((Callback callback, object argument) in _callbacks[(int)kind])
            callback(kind, argument);
    }
}

internal static partial class PvrRuntime
{
    internal static PvrEventManager Events { get; } = new();
}
