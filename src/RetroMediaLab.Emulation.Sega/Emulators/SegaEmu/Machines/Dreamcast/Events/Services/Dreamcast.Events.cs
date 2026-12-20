namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastEvents
{
    internal delegate void Callback(DreamcastEvent kind, nint argument);

    private static readonly DreamcastEvents Instance = new();
    private readonly List<(Callback Callback, nint Argument)>[] _callbacks = new List<(Callback, nint)>[(int)DreamcastEvent.Max + 1];

    private DreamcastEvents()
    {
        for (int i = 0; i < _callbacks.Length; i++)
            _callbacks[i] = [];
    }

    internal static void Listen(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Register(kind, callback, argument);

    internal static void Unlisten(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Unregister(kind, callback, argument);

    internal static void Broadcast(DreamcastEvent kind) => Instance.BroadcastInternal(kind);

    private Action<DreamcastEvent>? _machineReaction;

    internal static void BindMachine(Action<DreamcastEvent> reaction) => Instance._machineReaction = reaction;

    internal static void UnbindMachine(Action<DreamcastEvent> reaction)
    {
        if (Instance._machineReaction == reaction)
            Instance._machineReaction = null;
    }

    private void Register(DreamcastEvent kind, Callback callback, nint argument)
    {
        Unregister(kind, callback, argument);
        _callbacks[(int)kind].Add((callback, argument));
    }

    private void Unregister(DreamcastEvent kind, Callback callback, nint argument)
    {
        var callbacks = _callbacks[(int)kind];
        int index = callbacks.IndexOf((callback, argument));
        if (index >= 0)
            callbacks.RemoveAt(index);
    }

    private void BroadcastInternal(DreamcastEvent kind)
    {
        _machineReaction?.Invoke(kind);
        foreach ((Callback callback, nint argument) in _callbacks[(int)kind])
            callback(kind, argument);
    }
}
