using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private sealed class CpuOwnerRequest(Action action)
    {
        internal readonly Action Action = action;
        internal bool Completed;
        internal ExceptionDispatchInfo? Failure;

        internal void Execute()
        {
            try { Action(); }
            catch (Exception error) { Failure = ExceptionDispatchInfo.Capture(error); }
            finally { Volatile.Write(ref Completed, true); }
        }
    }

    private ExecutionWorker? _subCpuWorker;
    private ConcurrentQueue<CpuOwnerRequest>? _hostCpuRequests, _subCpuRequests;
    private AutoResetEvent? _hostCpuActivity, _subCpuActivity;
    private Action? _subCpuOperation;
    private Action<Scd, uint>? _subCpuCommand;
    private uint _subCpuArgument;
    private int _completedSubCycles;
    private bool _subCpuWorkDone, _subCpuWorkActive;
    private int _hostCpuOwner, _subCpuOwner;

    private bool UseSubCpuWorker { get; set; }
    private bool NeedsHostCpuDispatch => _subCpuWorker is not null &&
        Environment.CurrentManagedThreadId != _hostCpuOwner;
    private bool NeedsSubCpuDispatch => _subCpuWorker is not null &&
        Environment.CurrentManagedThreadId != _subCpuOwner;

    private void EnsureSubCpuWorker()
    {
        if (!UseSubCpuWorker || _subCpuWorker is not null) return;
        _hostCpuOwner = Environment.CurrentManagedThreadId;
        _completedSubCycles = _cpu.Cycles;
        ReleaseSubExecutionResources();
        bool ready = false;
        try
        {
            _hostCpuRequests = new();
            _subCpuRequests = new();
            _hostCpuActivity = new(false);
            _subCpuActivity = new(false);
            _subCpuWorker = new(() =>
            {
                _subCpuOwner = Environment.CurrentManagedThreadId;
                return new ManagedExecution((budget, _) =>
                {
                    try
                    {
                        if (_subCpuOperation is { } command) command();
                        else _subCpuCommand!(this, _subCpuArgument);
                        return new(budget, false);
                    }
                    finally
                    {
                        // Publish the clock before signalling completion. The host can
                        // read it until the next command without waking this owner.
                        _completedSubCycles = _cpu.Cycles;
                        Volatile.Write(ref _subCpuWorkDone, true);
                        _hostCpuActivity!.Set();
                    }
                }, _cpu.RequestExecutionExit, ReleaseSubExecutionResources);
            }, "Mega-CD secondary CPU");
            _subCpuWorker.Start();
            ready = true;
        }
        finally { if (!ready) CloseSubCpuWorker(); }
    }

    private void ExecuteSubCpuOperation(Action operation)
    {
        if (_subCpuWorker is null || Environment.CurrentManagedThreadId == _subCpuOwner)
        {
            operation();
            return;
        }
        if (Environment.CurrentManagedThreadId != _hostCpuOwner)
            throw new InvalidOperationException(nameof(ExecuteSubCpuOperation));

        if (_subCpuWorkActive)
        {
            // The secondary CPU is waiting for this host callback. Execute the
            // reciprocal request on its owner before returning from that callback.
            var request = new CpuOwnerRequest(operation);
            _subCpuRequests!.Enqueue(request);
            _subCpuActivity!.Set();
            WaitCpuRequest(request, _hostCpuRequests!, _hostCpuActivity!);
            return;
        }

        DispatchSubCpu(operation, null, 0);
    }

    private void ExecuteSubCpuOperation(uint argument, Action<Scd, uint> command)
    {
        if (!NeedsSubCpuDispatch) command(this, argument);
        else if (_subCpuWorkActive) ExecuteSubCpuOperation<uint>(argument, command);
        else DispatchSubCpu(null, command, argument);
    }

    private void DispatchSubCpu(Action? operation, Action<Scd, uint>? command, uint argument)
    {
        if (Environment.CurrentManagedThreadId != _hostCpuOwner || _subCpuWorkActive)
            throw new InvalidOperationException(nameof(DispatchSubCpu));

        _subCpuOperation = operation;
        _subCpuCommand = command;
        _subCpuArgument = argument;
        _subCpuWorkActive = true;
        try
        {
            Volatile.Write(ref _subCpuWorkDone, false);
            long sequence = _subCpuWorker!.Dispatch(1);
            while (!Volatile.Read(ref _subCpuWorkDone))
            {
                ProcessCpuRequests(_hostCpuRequests!, _hostCpuActivity!);
                if (!Volatile.Read(ref _subCpuWorkDone)) _hostCpuActivity!.WaitOne();
            }
            _subCpuWorker.WaitCompletion(sequence);
        }
        finally
        {
            _subCpuWorkActive = false;
            _subCpuOperation = null;
            _subCpuCommand = null;
        }
    }

    private void ExecuteSubCpuOperation<T>(T argument, Action<Scd, T> operation)
        => ExecuteSubCpuOperation(() => operation(this, argument));

    private void ExecuteHostCpuOperation<T>(T argument, Action<Scd, T> operation)
        => ExecuteHostCpuOperation(() => operation(this, argument));

    private void ExecuteHostCpuOperation(Action operation)
    {
        if (!NeedsHostCpuDispatch)
        {
            operation();
            return;
        }
        if (Environment.CurrentManagedThreadId != _subCpuOwner)
            throw new InvalidOperationException(nameof(ExecuteHostCpuOperation));
        var request = new CpuOwnerRequest(operation);
        _hostCpuRequests!.Enqueue(request);
        _hostCpuActivity!.Set();
        WaitCpuRequest(request, _subCpuRequests!, _subCpuActivity!);
    }

    private T ReadHostCpu<T>(Func<T> read)
    {
        T value = default!;
        ExecuteHostCpuOperation(() => value = read());
        return value;
    }

    private TResult ReadHostCpu<TArgument, TResult>(TArgument argument,
        Func<Scd, TArgument, TResult> read)
    {
        TResult value = default!;
        ExecuteHostCpuOperation(() => value = read(this, argument));
        return value;
    }

    private T ReadSubCpu<T>(Func<T> read)
    {
        T value = default!;
        ExecuteSubCpuOperation(() => value = read());
        return value;
    }

    private void WaitCpuRequest(CpuOwnerRequest request,
        ConcurrentQueue<CpuOwnerRequest> incoming, AutoResetEvent activity)
    {
        while (!Volatile.Read(ref request.Completed))
        {
            ProcessCpuRequests(incoming, activity);
            if (!Volatile.Read(ref request.Completed)) activity.WaitOne();
        }
        request.Failure?.Throw();
    }

    private void ProcessCpuRequests(ConcurrentQueue<CpuOwnerRequest> requests,
        AutoResetEvent ownActivity)
    {
        while (requests.TryDequeue(out CpuOwnerRequest? request))
        {
            request.Execute();
            // Wake the opposite owner, which may itself be processing a nested request.
            if (ReferenceEquals(ownActivity, _hostCpuActivity)) _subCpuActivity!.Set();
            else _hostCpuActivity!.Set();
        }
    }

    private void CloseSubCpuWorker()
    {
        if (_subCpuWorkActive)
            throw new InvalidOperationException(nameof(CloseSubCpuWorker));
        try { _subCpuWorker?.Dispose(); }
        finally
        {
            _subCpuWorker = null;
            _subCpuOperation = null;
            _subCpuCommand = null;
            try { _hostCpuActivity?.Dispose(); }
            finally
            {
                _hostCpuActivity = null;
                _subCpuActivity?.Dispose();
                _subCpuActivity = null;
                _hostCpuRequests = _subCpuRequests = null;
                _subCpuOwner = _hostCpuOwner = 0;
            }
        }
    }
}
