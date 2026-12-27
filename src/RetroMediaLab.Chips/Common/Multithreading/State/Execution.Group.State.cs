using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionGroup
{
    private readonly object _gate = new();
    private readonly HashSet<Registration> _members = [];
    private int _active;
    private bool _exclusive;
    private int _exclusiveThreadId;
    private bool _disposed;
}
