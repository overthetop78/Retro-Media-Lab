using System.Diagnostics;
using System.Runtime.ExceptionServices;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private DreamcastExecutionWorker? _vblankProducer;

    internal void Start()
    {
        if (!Options.ThreadedRendering.Value || !Options.VblankPacing.Value)
            StopProducer(ref _vblankProducer);
        if (_state == State.Running)
            return;
        if (_state != State.Loaded)
        {
            Trace.TraceWarning(ErrorMessages.StartState((int)_state));
            return;
        }

        bool started = false;
        Exception? failure = null;
        try
        {
            _state = State.Running;
            Sh4.SetMemoryHandlers();
            ConfigureSessionFramebuffer();
            Sh4.SetUpSerialPort();
            Sh4.ProtectWatchedMemory();

            if (Options.ThreadedRendering.Value && !Options.VblankPacing.Value)
            {
                lock (_mutex)
                {
                    ReleaseCpuExecutionOwner();
                    GetSh4Executor().Start();
                    _continuousProducer = new DreamcastExecutionWorker(
                        RunThread, CancelVblankExecution, Holly.GraphicsWakeRenderConsumer,
                        ReleaseCpuExecutionOwner);
                    _continuousGeneration = _continuousProducer.Request();
                }
            }
            else
            {
                _stopRequested = false;
                AudioOutput.Reset();
            }

            Events.Broadcast(DreamcastEvent.Resume);
            started = true;
        }
        catch (Exception error) { failure = error; }
        finally
        {
            if (!started)
            {
                _state = State.Error;
                Release(ref failure, () => StopProducer(ref _vblankProducer));
                Release(ref failure, () => StopProducer(ref _continuousProducer));
            }
        }
        if (failure is not null)
            FailExecution(failure, notifyPause: true);
    }

    internal void Stop()
    {
        bool wasRunning = _state == State.Running;
        Exception? failure = null;
        try
        {
            if (wasRunning)
            {
                lock (_mutex)
                {
                    _state = State.Loaded;
                    GetSh4Executor().Stop();
                }
            }
        }
        catch (Exception error) { failure = error; }
        finally
        {
            Release(ref failure, () => StopProducer(ref _vblankProducer));
            Release(ref failure, () => StopProducer(ref _continuousProducer));
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
        if (!wasRunning) return;
        if (Options.ThreadedRendering.Value && !Options.VblankPacing.Value)
        {
            if (_continuousProducer?.IsWorkerThread == true)
            {
                return;
            }
            Holly.GraphicsCancelEmulationWait();
            NvMemory.SaveFiles();
            Events.Broadcast(DreamcastEvent.Pause);
        }
        else
        {
#if ANDROID
            _stopRequested = true;
#else
            AudioOutput.Reset();
            NvMemory.SaveFiles();
            Events.Broadcast(DreamcastEvent.Pause);
#endif
        }
    }

    private void RunThread()
    {
        AudioOutput.Reset();
        try
        {
            if (_state == State.Running
                && _continuousProducer?.ExitRequested != true)
            {
                _startTime = Sh4.GetClockCycles();
                RunInternal();
            }
        }
        catch (Exception error) { FailExecution(error, notifyPause: false); }
        finally
        {
            AudioOutput.Reset();
        }
    }

    private bool CheckStatus(bool wait = false)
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
                Exception? failure = null;
                try { result.Complete(generation); }
                catch (Exception error) { failure = error; }
                finally { Release(ref failure, () => StopProducer(ref _continuousProducer)); }
                if (failure is not null) ExceptionDispatchInfo.Throw(failure);
            }
            return false;
        }
        catch (Exception error)
        {
            _state = State.Error;
            try { Events.Broadcast(DreamcastEvent.Pause); }
            catch (Exception notificationError) { throw new AggregateException(error, notificationError); }
            throw;
        }
    }

    private void CancelVblankExecution()
    {
        Exception? failure = null;
        try { GetSh4Executor().Stop(); }
        catch (Exception error) { failure = error; }
        finally
        {
            Release(ref failure, AicaChip.RequestExecutionExit);
            Release(ref failure, Holly.GraphicsCancelEmulationWait);
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    private void StopProducer(ref DreamcastExecutionWorker? producerSlot)
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex)
            producer = producerSlot;
        if (producer is null)
            return;
        try
        {
            producer.Dispose();
        }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(producerSlot, producer) && !producer.IsAlive)
                    producerSlot = null;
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
        catch (Exception error)
        {
            Exception? failure = error;
            if (continuous) Release(ref failure, () => StopProducer(ref _continuousProducer));
            else Release(ref failure, () => StopProducer(ref _vblankProducer));
            ExceptionDispatchInfo.Throw(failure!);
            throw;
        }
    }

    private void DrainVblankProducer()
    {
        if (_vblankProducer?.IsWorkerThread == true) return;
        Exception? failure = null;
        try { _vblankProducer?.Drain(); }
        catch (Exception error) { failure = error; }
        finally { Release(ref failure, () => StopProducer(ref _vblankProducer)); }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    private void ReleaseCpuExecutionOwner()
    {
        Exception? failure = null;
        try { _recompiler?.ReleaseExecutionResources(); }
        catch (Exception error) { failure = error; }
        finally
        {
            Release(ref failure, AicaChip.ReleaseExecutionResources);
            Release(ref failure, _runner.Term);
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }
}
