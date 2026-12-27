using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
    public long Dispatch(ulong budget)
    {
        OwnerCommandScope.RejectExecution();
        ArgumentOutOfRangeException.ThrowIfZero(budget);
        lock (_gate)
        {
            EnsureReady();
            if (_stopping || _paused || _pausing || _pending || _executing ||
                _commandExecuting || _commands.Count != 0 || _resultReady)
                throw InvalidState();
            _sequence = checked(_sequence + 1);
            _budget = budget;
            _pending = true;
            Monitor.PulseAll(_gate);
            return _sequence;
        }
    }

    public ExecutionWorkResult WaitCompletion(long sequence)
    {
        OwnerCommandScope.RejectExecution();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (IsOwnerThread() || !_started || sequence != _sequence ||
                sequence <= _consumedSequence || _waiting) throw InvalidState();
            _waiting = true;
            try
            {
                while (!_resultReady && !_finished) Monitor.Wait(_gate);
                _failure?.Throw();
                if (!_resultReady) throw InvalidState();
                ExecutionWorkResult result = _result;
                _resultReady = false;
                _consumedSequence = sequence;
                return result;
            }
            finally { _waiting = false; }
        }
    }

    private void CancelPending()
    {
        if (!_pending) return;
        _pending = false;
        _result = new(0, true);
        _resultReady = true;
    }
}
