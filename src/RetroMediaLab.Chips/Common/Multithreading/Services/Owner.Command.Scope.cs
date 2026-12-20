using System;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal static class OwnerCommandScope
{
    [ThreadStatic] private static bool _active;

    internal static void RejectExecution()
    {
        if (_active) throw MultithreadingErrors.Create(MultithreadingErrorCode.WorkerState);
    }

    internal static Scope Enter()
    {
        RejectExecution();
        _active = true;
        return new Scope(Environment.CurrentManagedThreadId);
    }

    internal readonly ref struct Scope
    {
        private readonly int _ownerThreadId;
        internal Scope(int ownerThreadId) => _ownerThreadId = ownerThreadId;
        public void Dispose()
        {
            if (!_active || _ownerThreadId != Environment.CurrentManagedThreadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.WorkerState);
            _active = false;
        }
    }
}
