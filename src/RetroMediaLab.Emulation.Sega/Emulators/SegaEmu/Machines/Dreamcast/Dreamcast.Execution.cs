using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private partial void RunInternal()
    {
        _runner.Init();
        try
        {
            if (_singleStep)
            {
                GetSh4Executor().Step();
                _singleStep = false;
            }
            else if (_stepRangeTo != 0)
            {
                while (Sh4.ProgramCounter >= _stepRangeFrom
                    && Sh4.ProgramCounter < _stepRangeTo)
                {
                    GetSh4Executor().Step();
                }
                _stepRangeFrom = 0;
                _stepRangeTo = 0;
            }
            else
            {
                do
                {
                    _resetRequested = false;
                    GetSh4Executor().Run();
                    if (_resetRequested)
                    {
                        DreamcastFirmwareStorage.SaveFiles();
                        Reset(false);
                        if (!RestartCpu())
                            _resetRequested = false;
                    }
                }
                while (_resetRequested);
            }
        }
        catch
        {
            _runner.Term();
            throw;
        }
    }

    internal partial void Run()
    {
        Sh4Machine.Verify(_state == State.Running);
        _startTime = Sh4.GetClockCycles();
        if (!_singleStep && _stepRangeTo == 0)
            GetSh4Executor().Start();
        try
        {
            RunInternal();
            if (Ggpo.Active())
                Ggpo.NextFrame();
        }
        catch (Exception error)
        {
            Trace.TraceError($"Exception: {error.Message}");
            SetNetworkState(false);
            _state = State.Error;
            GetSh4Executor().Stop();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            throw;
        }
    }

    internal partial void Step()
    {
        _singleStep = true;
        Start();
        Stop();
    }

    internal partial void StepRange(uint from, uint to)
    {
        _stepRangeFrom = from;
        _stepRangeTo = to;
        Start();
        Stop();
    }

    internal partial bool RestartCpu()
    {
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            GetSh4Executor().Start();
            return true;
        }
    }

    internal partial Sh4Execution GetSh4Executor()
    {
#if !SH4_DYNAREC_NONE
        if (DreamcastOptions.DynarecEnabled.Value)
            return _recompiler!;
#endif
        return _interpreter!;
    }
}
