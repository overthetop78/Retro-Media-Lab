using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ManagedExecution
{
    private readonly Func<ulong, CancellationToken, ExecutionWorkResult> _execute;
    private readonly Action _requestExit;
    private readonly Action? _dispose;
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;
    private ExecutionGroup.Registration? _registration;
    private bool _running, _disposed;
}
