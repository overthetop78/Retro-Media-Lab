using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastThreadRunner
{
    private readonly object _gate = new();
    private List<Action> _tasks = [];
    private int _threadId;
    private long _generation;

    internal void Init()
    {
        lock (_gate)
            Volatile.Write(ref _threadId, Environment.CurrentManagedThreadId);
    }

    internal void Term()
    {
        lock (_gate)
        {
            _generation++;
            _tasks.Clear();
            Volatile.Write(ref _threadId, 0);
        }
    }

    internal void RunOnThread(Action action)
    {
        lock (_gate)
        {
            int thread = _threadId;
            if (thread != 0 && thread != Environment.CurrentManagedThreadId)
            {
                _tasks.Add(action);
                return;
            }
        }
        action();
    }

    internal void ExecuteTasks()
    {
        Debug.Assert(Volatile.Read(ref _threadId) == Environment.CurrentManagedThreadId);
        List<Action> localTasks;
        long generation;
        lock (_gate)
        {
            if (_tasks.Count == 0)
                return;
            localTasks = _tasks;
            _tasks = [];
            generation = _generation;
        }
        foreach (Action action in localTasks)
        {
            lock (_gate)
                if (generation != _generation)
                    return;
            action();
        }
    }
}
