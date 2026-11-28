using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastThreadRunner
{
    private readonly object _gate = new();
    private List<Action> _tasks = [];
    private int _threadId;

    internal void Init() => Volatile.Write(ref _threadId, Environment.CurrentManagedThreadId);

    internal void Term() => Volatile.Write(ref _threadId, 0);

    internal void RunOnThread(Action action)
    {
        int thread = Volatile.Read(ref _threadId);
        if (thread == 0 || thread == Environment.CurrentManagedThreadId)
        {
            action();
            return;
        }

        lock (_gate)
            _tasks.Add(action);
    }

    internal void ExecuteTasks()
    {
        Debug.Assert(Volatile.Read(ref _threadId) == Environment.CurrentManagedThreadId);
        List<Action> localTasks;
        lock (_gate)
        {
            localTasks = _tasks;
            _tasks = [];
        }
        foreach (Action action in localTasks)
            action();
    }
}
