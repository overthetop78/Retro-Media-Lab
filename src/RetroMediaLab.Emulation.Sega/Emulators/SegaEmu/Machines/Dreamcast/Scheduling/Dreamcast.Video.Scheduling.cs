using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal bool Render()
    {
        if (!Options.ThreadedRendering.Value || !Options.VblankPacing.Value)
            StopProducer(ref _vblankProducer);
        if (!Options.ThreadedRendering.Value)
        {
            StopProducer(ref _continuousProducer);
            if (_stopRequested)
            {
                _stopRequested = false;
                AudioOutput.Reset();
                NvMemory.SaveFiles();
                Events.Broadcast(DreamcastEvent.Pause);
                return false;
            }
            if (_state != State.Running)
                return false;
            Run();
            return true;
        }
        if (Options.VblankPacing.Value)
            return RenderVblankBudget();
        if (!CheckStatus())
            return false;
        if (_state != State.Running)
            return false;
        return Holly.GraphicsSingleFrame(true);
    }

    private bool RenderVblankBudget()
    {
        DreamcastExecutionWorker producer;
        long generation;
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            if (_vblankProducer is { IsAlive: false } finished)
            {
                finished.Dispose();
                _vblankProducer = null;
            }
            if (_vblankProducer is null)
            {
                ReleaseCpuExecutionOwner();
                _vblankProducer = new DreamcastExecutionWorker(
                    Run, CancelVblankExecution, Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
            }
            producer = _vblankProducer;
            generation = producer.Request();
        }
        Exception? failure = null;
        try
        {
            Holly.GraphicsRenderUntilProducerStops(() => producer.IsCompleted(generation));
        }
        catch (Exception error)
        {
            failure = error;
            _state = State.Error;
            Release(ref failure, CancelVblankExecution);
        }
        finally
        {
            try { producer.Complete(generation); }
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
            finally
            {
                if (failure is not null || _state == State.Error)
                {
                    _state = State.Error;
                    Release(ref failure, () => StopProducer(ref _vblankProducer));
                }
            }
        }
        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();

        return true;
    }

    internal void VBlank()
    {
        NvMemory.SaveFiles();
        Events.Broadcast(DreamcastEvent.VBlank);
        _runner.ExecuteTasks();
        if (!Options.VblankPacing.Value
            && unchecked(Sh4.GetClockCycles() - _startTime) <= DreamcastVideoSchedulingConstants.UnpacedVblankBudgetMilliseconds * (Sh4Machine.MainClock / 1000))
            return;
        if (!Options.ThreadedRendering.Value || Options.VblankPacing.Value)
            GetSh4Executor().Stop();
    }
}
