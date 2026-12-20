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
                        _subCpuOperation!();
                        return new(budget, false);
                    }
                    finally
                    {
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

        _subCpuOperation = operation;
        Volatile.Write(ref _subCpuWorkDone, false);
        long sequence = _subCpuWorker.Dispatch(1);
        _subCpuWorkActive = true;
        try
        {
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
