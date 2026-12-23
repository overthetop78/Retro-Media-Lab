namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastEvents
{
    internal delegate void Callback(DreamcastEvent kind, nint argument);


    private readonly List<(Callback Callback, nint Argument)>[] _callbacks = new List<(Callback, nint)>[(int)DreamcastEvent.Max + 1];

    internal DreamcastEvents()
    {
        for (int i = 0; i < _callbacks.Length; i++)
            _callbacks[i] = [];
    }

    private Action<DreamcastEvent>? _machineReaction;

    internal void BindMachine(Action<DreamcastEvent> reaction) => _machineReaction = reaction;

    internal void UnbindMachine(Action<DreamcastEvent> reaction)
    {
        if (_machineReaction == reaction)
            _machineReaction = null;
    }

    internal void Listen(DreamcastEvent kind, Callback callback, nint argument = 0)
    {
        Unlisten(kind, callback, argument);
        _callbacks[(int)kind].Add((callback, argument));
    }

    internal void Unlisten(DreamcastEvent kind, Callback callback, nint argument = 0)
    {
        var callbacks = _callbacks[(int)kind];
        int index = callbacks.IndexOf((callback, argument));
        if (index >= 0)
            callbacks.RemoveAt(index);
    }

    internal void Broadcast(DreamcastEvent kind)
    {
        _machineReaction?.Invoke(kind);
        foreach ((Callback callback, nint argument) in _callbacks[(int)kind])
            callback(kind, argument);
    }
}
