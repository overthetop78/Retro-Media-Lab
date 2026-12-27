using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
    private sealed class OwnerCommand(Action<IExecutionWork> action)
    {
        internal readonly Action<IExecutionWork> Action = action;
        internal bool Completed;
        internal ExceptionDispatchInfo? Failure;
    }

    private readonly object _gate = new();
    private readonly Func<IExecutionWork> _factory;
    private readonly string? _name;
    private readonly Queue<OwnerCommand> _commands = new();
    private Thread? _thread;
    private IExecutionWork? _work;
    private CancellationTokenSource? _quantumCancellation;
    private ExceptionDispatchInfo? _failure;
    private bool _started, _ready, _finished, _stopping, _paused, _pausing;
    private bool _pending, _executing, _commandExecuting, _resultReady, _waiting, _disposed;
    private int _signals, _pauseThreadId;
    private ulong _budget;
    private long _sequence, _consumedSequence;
    private ExecutionWorkResult _result;
}
