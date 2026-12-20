using System.Threading;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4FaultMemoryRegistry
{
    private static readonly object Gate = new();
    private static Registration[] _spaces = [];

    internal sealed class Registration(Sh4AddressSpace memory) : IDisposable
    {
        private readonly Sh4AddressSpace _memory = memory;
        internal int Readers;
        internal int Retired;

        internal bool Handle(nuint address)
        {
            if (Volatile.Read(ref Retired) != 0) return false;
            Interlocked.Increment(ref Readers);
            try
            {
                if (Volatile.Read(ref Retired) != 0) return false;
                ISh4MemoryMap map = _memory.ExternalMemoryMap;
                return map.HandleWriteFault(address)
                    || _memory.HandleRamWriteAccess(address)
                    || map.HandlePeripheralWriteFault(address);
            }
            finally { Interlocked.Decrement(ref Readers); }
        }

        // The machine has stopped and joined this owner's execution first.
        public void Dispose()
        {
            lock (Gate)
            {
                int index = Array.IndexOf(_spaces, this);
                if (index >= 0)
                {
                    var remaining = new Registration[_spaces.Length - 1];
                    Array.Copy(_spaces, 0, remaining, 0, index);
                    Array.Copy(_spaces, index + 1, remaining, index, remaining.Length - index);
                    Volatile.Write(ref Retired, 1);
                    Volatile.Write(ref _spaces, remaining);
                }
            }
            var wait = new SpinWait();
            while (Volatile.Read(ref Readers) != 0) wait.SpinOnce();
        }
    }

    internal static Registration Register(Sh4AddressSpace memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        lock (Gate)
        {
            var registration = new Registration(memory);
            var next = new Registration[_spaces.Length + 1];
            Array.Copy(_spaces, next, _spaces.Length);
            next[^1] = registration;
            Volatile.Write(ref _spaces, next);
            return registration;
        }
    }

    internal static bool Handle(nuint address)
    {
        foreach (Registration space in Volatile.Read(ref _spaces))
            if (space.Handle(address)) return true;
        return false;
    }
}
