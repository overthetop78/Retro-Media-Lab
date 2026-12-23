using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void RunInternal()
    {
        _runner.Init();
        do
        {
            _resetRequested = false;
            GetSh4Executor().Run();
            if (_resetRequested)
            {
                NvMemory.SaveFiles();
                Reset(false);
                if (!RestartCpu())
                    _resetRequested = false;
            }
        }
        while (_resetRequested);
    }

    internal void Run()
    {
        Sh4Machine.Verify(_state == State.Running);
        try
        {
            _startTime = Sh4.GetClockCycles();
            GetSh4Executor().Start();
            RunInternal();
        }
        catch (Exception error) { FailExecution(error, notifyPause: true); }
    }

    private void FailExecution(Exception error, bool notifyPause)
    {
        Exception? failure = error;
        _state = State.Error;
        Release(ref failure, _runner.Term);
        Release(ref failure, () => GetSh4Executor().Stop());
        Release(ref failure, () => SetNetworkState(false));
        if (notifyPause)
            Release(ref failure, () => Events.Broadcast(DreamcastEvent.Pause));
        ExceptionDispatchInfo.Capture(failure!).Throw();
    }

    internal bool RestartCpu()
    {
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            Sh4Execution executor = GetSh4Executor();
            executor.Start();
            // A concurrent stop must not be overwritten by this restart.
            if (_continuousProducer?.ExitRequested == true || _vblankProducer?.ExitRequested == true)
            {
                executor.Stop();
                return false;
            }
            return true;
        }
    }

    internal Sh4Execution GetSh4Executor()
    {
#if !SH4_DYNAREC_NONE
        if (Options.DynarecEnabled.Value)
            return _recompiler!;
#endif
        return _interpreter!;
    }
}
