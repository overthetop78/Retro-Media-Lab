using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
        private sealed class Page
        {
            internal readonly int Space;
            internal readonly ulong Address;
            internal readonly Backing Owner;
            internal NativePage* Native;
            internal Page(int space, ulong address, Backing owner, NativePage* native)
            {
                Space = space;
                Address = address;
                Owner = owner;
                Native = native;
            }
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemoryLayout _layout;
        private readonly NativeAddressTable?[] _tables;
        private readonly Dictionary<(int Space, ulong Address), Page> _pages = [];
        private readonly Dictionary<(nint Host, int Length), Backing> _backings = [];
        private readonly List<Page> _retired = [];
        private readonly List<WeakReference<ICodeInvalidationTarget>> _observers = [];
        private readonly List<WeakReference<ExecutionLease>> _executions = [];
        private int _activeExecutions;
        private NativeMemorySpace* _native;
        private NativePage* _missing;
        private ulong _version;
        private bool _disposed;

    }
}
