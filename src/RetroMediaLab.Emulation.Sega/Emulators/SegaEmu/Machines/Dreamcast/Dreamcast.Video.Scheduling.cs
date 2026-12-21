using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial bool Render()
    {
        if (!Options.ThreadedRendering.Value || !Options.VblankPacing.Value)
            StopVblankProducer();
        if (!Options.ThreadedRendering.Value)
        {
            StopContinuousProducer();
            if (_stopRequested)
            {
                _stopRequested = false;
                AudioOutput.Reset();
                FirmwareStorage.SaveFiles();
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
        Exception? renderFailure = null;
        try
        {
            Holly.GraphicsRenderUntilProducerStops(() => producer.IsCompleted(generation));
        }
        catch (Exception error)
        {
            renderFailure = error;
            _state = State.Error;
            CancelVblankExecution();
            throw;
        }
        finally
        {
            bool producerFailed = true;
            try
            {
                producer.Complete(generation);
                producerFailed = false;
            }
            catch (Exception executionFailure) when (renderFailure is not null)
            {
                throw new AggregateException(renderFailure, executionFailure);
            }
            finally
            {
                if (producerFailed || renderFailure is not null || _state == State.Error)
                {
                    _state = State.Error;
                    StopVblankProducer();
                }
            }
        }

        return true;
    }

    internal partial void VBlank()
    {
        Events.Broadcast(DreamcastEvent.VBlank);
        _runner.ExecuteTasks();
        if (!Options.VblankPacing.Value
            && unchecked(Sh4.GetClockCycles() - _startTime) <= DreamcastVideoSchedulingConstants.UnpacedVblankBudgetMilliseconds * (Sh4Machine.MainClock / 1000))
            return;
        if (Netplay.Active())
            Netplay.EndOfFrame();
        else if (!Options.ThreadedRendering.Value || Options.VblankPacing.Value)
            GetSh4Executor().Stop();
    }
}
