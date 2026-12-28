using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo;

internal sealed partial class BbcMasterTurboBoard
{
    private bool _useCoprocessorWorker;
    private ExecutionWorker? _coprocessorWorker;
    private long _coprocessorSequence;
    private bool _coprocessorDone;

    private bool TryConfigureCoprocessorThreading(string key, string value)
    {
        if (key != CoprocessorThreadingConstants.Option) return false;
        bool enabled = value switch
        {
            EmulationSettingConstants.Enabled => true,
            EmulationSettingConstants.Disabled => false,
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
        if (enabled != _useCoprocessorWorker)
        {
            CloseCoprocessorWorker();
            _useCoprocessorWorker = enabled;
        }
        return true;
    }

    private void EnsureCoprocessorWorker()
    {
        if (!_useCoprocessorWorker || _coprocessorWorker is not null) return;
        _turbo.ReleaseExecutionResources();
        _turbo.EnableTubeOwnerDispatch();
        bool ready = false;
        try
        {
            _coprocessorWorker = new(() =>
            {
                _turbo.BindExecutionOwner();
                return new ManagedExecution((budget, _) =>
                {
                    try
                    {
                        _turbo.RunHostCycles(checked((long)budget));
                        return new(budget, false);
                    }
                    finally
                    {
                        Volatile.Write(ref _coprocessorDone, true);
                        _turbo.SignalTubeActivity();
                    }
                }, static () => { }, _turbo.ReleaseExecutionResources);
            }, "Master Turbo Tube");
            _coprocessorWorker.Start();
            ready = true;
        }
        finally { if (!ready) CloseCoprocessorWorker(); }
    }

    private int _pendingHostCycles;
    private bool _inHostFrame;

    private void DispatchPendingCycles()
    {
        if (_pendingHostCycles == 0) return;
        WaitForCoprocessor();
        int elapsed = _pendingHostCycles;
        _pendingHostCycles = 0;
        if (_coprocessorWorker is null)
        {
            _turbo.RunHostCycles(elapsed);
            return;
        }
        Volatile.Write(ref _coprocessorDone, false);
        _coprocessorSequence = _coprocessorWorker.Dispatch((ulong)elapsed);
    }

    private void SynchronizeCoprocessor()
    {
        DispatchPendingCycles();
        WaitForCoprocessor();
    }

    private void WaitForCoprocessor()
    {
        long sequence = _coprocessorSequence;
        if (sequence == 0) return;
        while (!Volatile.Read(ref _coprocessorDone))
        {
            _turbo.ProcessTubeRequests();
            if (!Volatile.Read(ref _coprocessorDone)) _turbo.WaitTubeActivity();
        }
        _turbo.ProcessTubeRequests();
        try { _coprocessorWorker!.WaitCompletion(sequence); }
        finally { _coprocessorSequence = 0; }
    }

    private void CloseCoprocessorWorker()
    {
        try { SynchronizeCoprocessor(); }
        finally
        {
            try { _coprocessorWorker?.Dispose(); }
            finally
            {
                _coprocessorWorker = null;
                try { _turbo.BindExecutionOwner(); }
                finally { _turbo.DisableTubeOwnerDispatch(); }
            }
        }
    }
}
