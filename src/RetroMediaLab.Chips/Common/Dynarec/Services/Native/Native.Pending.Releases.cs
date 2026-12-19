using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class PendingReleases
    {
        internal sealed class Record(Func<bool> release)
        {
            private readonly object _gate = new();
            private bool _done;
            internal bool Queued;
            internal Record? Next;
            internal Exception? LastFailure { get; private set; }
            internal bool TryNow()
            {
                lock (_gate)
                {
                    if (_done) return true;
                    try
                    {
                        if (!release()) return false;
                        _done = true;
                        LastFailure = null;
                        return true;
                    }
                    catch (Exception exception)
                    {
                        LastFailure = exception;
                        return false;
                    }
                }
            }
        }

        private static readonly object Gate = new();
        private static Record? _head;
        private static Record? _tail;
        private static int _count;
        internal static int Count { get { lock (Gate) return _count; } }

        internal static bool ReleaseOrQueue(Record record)
        {
            if (record.TryNow()) return true;
            Enqueue(record);
            return false;
        }

        private static void Enqueue(Record record)
        {
            lock (Gate)
            {
                if (record.Queued) return;
                record.Queued = true;
                record.Next = null;
                if (_tail is null) _head = record;
                else _tail.Next = record;
                _tail = record;
                _count++;
            }
        }

        internal static int Drain()
        {
            if (Volatile.Read(ref _count) == 0)
                return 0;

            int attempts;
            lock (Gate) attempts = _count;
            int released = 0;
            for (int i = 0; i < attempts; i++)
            {
                Record? record;
                lock (Gate)
                {
                    record = _head;
                    if (record is null) break;
                    _head = record.Next;
                    if (_head is null) _tail = null;
                    record.Next = null;
                    record.Queued = false;
                    _count--;
                }
                if (record.TryNow()) released++;
                else Enqueue(record);
            }
            return released;
        }
    }
}
