using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
    private void MainLoop()
    {
        IExecutionWork? work = null;
        Exception? failure = null;
        try
        {
            work = _factory() ?? throw InvalidState();
            lock (_gate) { _work = work; _ready = true; Monitor.PulseAll(_gate); }
            while (true)
            {
                OwnerCommand? command = null;
                ulong budget = 0;
                CancellationToken token = default;
                CancellationTokenSource? retired = null;
                lock (_gate)
                {
                    while (!_stopping && (_signals != 0 ||
                        (_commands.Count == 0 && (_paused || _pausing || !_pending))))
                        Monitor.Wait(_gate);
                    if (_stopping) break;
                    if (_commands.Count != 0)
                    {
                        command = _commands.Dequeue();
                        _commandExecuting = true;
                    }
                    else
                    {
                        if (_quantumCancellation is null || _quantumCancellation.IsCancellationRequested)
                        {
                            retired = _quantumCancellation;
                            _quantumCancellation = new CancellationTokenSource();
                        }
                        token = _quantumCancellation.Token;
                        budget = _budget;
                        _pending = false;
                        _executing = true;
                    }
                }
                if (command is not null)
                {
                    ExceptionDispatchInfo? commandFailure = null;
                    try
                    {
                        using OwnerCommandScope.Scope scope = OwnerCommandScope.Enter();
                        command.Action(work);
                    }
                    catch (Exception error) { commandFailure = ExceptionDispatchInfo.Capture(error); }
                    finally
                    {
                        lock (_gate)
                        {
                            command.Failure = commandFailure;
                            command.Completed = true;
                            _commandExecuting = false;
                            Monitor.PulseAll(_gate);
                        }
                    }
                    continue;
                }
                retired?.Dispose();
                ExecutionWorkResult result = work.Execute(budget, token);
                if (result.Executed > budget) throw InvalidState();
                lock (_gate)
                {
                    _result = result;
                    _resultReady = true;
                    _executing = false;
                    Monitor.PulseAll(_gate);
                }
            }
        }
        catch (Exception error) { failure = error; }
        finally
        {
            CancellationTokenSource? cancellation;
            lock (_gate)
            {
                BeginStop();
                while (_signals != 0)
                    try { Monitor.Wait(_gate); }
                    catch (ThreadInterruptedException error) { AddFailure(ref failure, error); }
                _work = null;
                cancellation = _quantumCancellation;
                _quantumCancellation = null;
            }
            try { work?.Dispose(); }
            catch (Exception error) { AddFailure(ref failure, error); }
            finally
            {
                try { cancellation?.Dispose(); }
                catch (Exception error) { AddFailure(ref failure, error); }
                lock (_gate)
                {
                    _failure = failure is null ? null : ExceptionDispatchInfo.Capture(failure);
                    _executing = false;
                    _commandExecuting = false;
                    _finished = true;
                    _ready = true;
                    Monitor.PulseAll(_gate);
                }
            }
        }
    }
}
