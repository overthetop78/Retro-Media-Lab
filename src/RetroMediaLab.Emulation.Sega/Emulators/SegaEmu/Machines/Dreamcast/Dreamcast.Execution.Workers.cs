using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private DreamcastExecutionWorker? _vblankProducer;

    internal partial void Start()
    {
        if (!DreamcastOptions.ThreadedRendering.Value || !DreamcastOptions.VblankPacing.Value)
            StopVblankProducer();
        if (_state == State.Running)
            return;
        if (_state != State.Loaded)
        {
            Trace.TraceWarning($"Unexpected emu state {(int)_state}");
            return;
        }

        _state = State.Running;
        Sh4.SetMemoryHandlers();
        ConfigureSessionFramebuffer();
        Sh4.SetUpSerialPort();
        Sh4.ProtectWatchedMemory();

        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            lock (_mutex)
            {
                ReleaseCpuExecutionOwner();
                GetSh4Executor().Start();
                _continuousProducer = new DreamcastExecutionWorker(
                    RunThread, CancelVblankExecution, Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
                try { _continuousGeneration = _continuousProducer.Request(); }
                catch
                {
                    try { _continuousProducer.Dispose(); }
                    finally { _continuousProducer = null; }
                    throw;
                }
            }
        }
        else
        {
            _stopRequested = false;
            DreamcastAudioOutput.Reset();
        }

        DreamcastEvents.Broadcast(DreamcastEvent.Resume);
    }

    internal partial void Stop()
    {
        if (_state != State.Running)
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
            return;
        }
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();

        try
        {
            lock (_mutex)
            {
                _state = State.Loaded;
                GetSh4Executor().Stop();
            }
        }
        finally
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
        }
        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            if (_continuousProducer?.IsWorkerThread == true)
            {
                StopContinuousProducer();
                return;
            }
            try
            {
                Holly.GraphicsCancelEmulationWait();
            }
            finally
            {
                try
                {
                    CheckStatus(true);
                }
                catch (DreamcastException error)
                {
                    Trace.TraceWarning(error.Message);
                    throw;
                }
            }
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
        }
        else
        {
#if ANDROID
            _stopRequested = true;
#else
            DreamcastAudioOutput.Reset();
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
#endif
        }
    }

    private void RunThread()
    {
        Thread.CurrentThread.Name ??= "SegaEmu-emu";
        DreamcastAudioOutput.Reset();
        try
        {
            while ((_state == State.Running || _singleStep || _stepRangeTo != 0)
                && _continuousProducer?.ExitRequested != true)
            {
                _startTime = Sh4.GetClockCycles();
                RunInternal();
                if (!Ggpo.NextFrame())
                    break;
            }
        }
        catch
        {
            SetNetworkState(false);
            GetSh4Executor().Stop();
            throw;
        }
        finally
        {
            DreamcastAudioOutput.Reset();
        }
    }

    private partial bool CheckStatus(bool wait)
    {
        try
        {
            DreamcastExecutionWorker? result;
            long generation;
            lock (_mutex)
            {
                result = _continuousProducer;
                generation = _continuousGeneration;
            }
            if (result is not null)
            {
                if (!wait && !result.IsCompleted(generation))
                    return true;
                try { result.Complete(generation); }
                finally { StopContinuousProducer(); }
            }
            return false;
        }
        catch
        {
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            _state = State.Error;
            throw;
        }
    }

    private void CancelVblankExecution()
    {
        try { GetSh4Executor().Stop(); }
        finally
        {
            try { AicaChip.RequestExecutionExit(); }
            finally { Holly.GraphicsCancelEmulationWait(); }
        }
    }

    private void StopVblankProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex)
            producer = _vblankProducer;
        if (producer is null)
            return;
        try
        {
            producer.Dispose();
        }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_vblankProducer, producer) && !producer.IsAlive)
                    _vblankProducer = null;
        }
    }

    private void StopContinuousProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex) producer = _continuousProducer;
        if (producer is null) return;
        try { producer.Dispose(); }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_continuousProducer, producer) && !producer.IsAlive)
                    _continuousProducer = null;
        }
    }

    private bool TryRunOnExecutionOwner(Action action)
    {
        DreamcastExecutionWorker? producer;
        long generation;
        bool continuous;
        lock (_mutex)
        {
            continuous = _continuousProducer is not null;
            producer = _continuousProducer ?? _vblankProducer;
            generation = _continuousGeneration;
        }
        if (producer is null || producer.IsWorkerThread) return false;
        try
        {
            if (!continuous)
            {
                producer.InvokeOwner(action);
                return true;
            }
            producer.InvokeOwner(() =>
            {
                action();
                if (_state == State.Running) GetSh4Executor().Start();
            });
            producer.Complete(generation);
            lock (_mutex)
                if (_state == State.Running && ReferenceEquals(_continuousProducer, producer))
                    _continuousGeneration = producer.Request();
            return true;
        }
        catch
        {
            if (continuous) StopContinuousProducer();
            else StopVblankProducer();
            throw;
        }
    }

    private void DrainVblankProducer()
    {
        if (_vblankProducer?.IsWorkerThread == true) return;
        try { _vblankProducer?.Drain(); }
        finally { StopVblankProducer(); }
    }

    private void ReleaseCpuExecutionOwner()
    {
        try { _recompiler?.ReleaseExecutionResources(); }
        finally
        {
            try { AicaChip.ReleaseExecutionResources(); }
            finally { _runner.Term(); }
        }
    }
}
