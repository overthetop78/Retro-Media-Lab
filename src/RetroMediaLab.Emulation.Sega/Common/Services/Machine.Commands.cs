using CommonControllerFunctions = RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions;
using CommonCoreHostFunctions = RetroMediaLab.Emulation.Sega.Common.Functions.CoreHostFunctions;
using AudioFunctions = RetroMediaLab.Emulation.Sega.Common.Functions.AudioFunctions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Common.Services;

internal sealed partial class Machine : IEmulatedMachine, IEmulationLifecycle, IEmulationInput,
    IEmulationMedia, IEmulationVideo, IEmulationAudio, IEmulationSavedStates, IEmulationRuntime
{

    private ValueTask QueueCommand(Action action, CancellationToken cancellationToken, EmulationMessageCategory category = EmulationMessageCategory.Machine, EmulationMessageCode code = EmulationMessageCode.MachineStartFailed)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (State is not EmulationMachineState.Running and not EmulationMachineState.Paused)
            throw MachineExceptions.MachineNotRunning();
        return CommonCoreHostFunctions.MachineExecution.EnqueueCommand(_commands, _gate, () =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                throw CommonCoreHostFunctions.Messages.Translate(error, category, code, new EmulationMachineMessageContext(Configuration.Model));
            }
        }, cancellationToken);
    }
    /// <summary>Exécute le changement de périphérique sur le thread propriétaire du cœur.</summary>
    /// <param name="port">Indice du port déjà converti depuis le contrat public.</param>
    /// <param name="type">Type interne accepté par le modèle et son adaptation.</param>
    /// <remarks>La configuration est publiée uniquement après la réussite du cœur. Une erreur conserve
    /// les anciennes associations et suit la traduction des erreurs déjà utilisée par les commandes.</remarks>
    private void SetControllerPortDevice(int port, PeripheralCategory type)
    {
        QueueCommand(() =>
        {
            var updated = CommonControllerFunctions.WithControllerType(Configuration, port, type);
            _core.SetControllerPortDevice(port, type);
            Configuration = updated;
        }, CancellationToken.None).AsTask().GetAwaiter().GetResult();
    }
    private void Run(CancellationToken cancellationToken)
    {
        CommonCoreHostFunctions.MachineExecution.RunCore(
            () => _core.Initialize(Configuration, _sessionDirectory, _saveDirectory),
            () =>
            {
                using var frameTimer = Configuration.Model == ModelConstants.Dreamcast && OperatingSystem.IsWindows()
                    ? CommonCoreHostFunctions.MachineExecution.CreateFrameTimer(cancellationToken)
                    : null;
                StartAudio();
                lock (_gate)
                {
                    State = EmulationMachineState.Running;
                    _started?.TrySetResult();
                }
                var nextFrame = Stopwatch.GetTimestamp();
                long videoSequence = 0;

                Action<Machine, AudioChunk> publishAudio = static (machine, audio) =>
                {
                    machine._audio.Write(audio);
                    machine.AudioChunkReady?.Invoke(machine, audio);
                };
                Action? publishDreamcastAudio = Configuration.Model == ModelConstants.Dreamcast ? () =>
                {
                    while (_core.TryDequeueAudio(out var audio) && audio is not null)
                        publishAudio(this, audio);
                } : null;

                CommonCoreHostFunctions.MachineExecution.RunLoop(_gate, _commands, () => _pauseRequested,
                    () => {
                        _core.SetAudioBufferStatus(_audio.BufferStatus);
                        if (publishDreamcastAudio is null) _core.RunFrame();
                        else _core.RunFrame(publishDreamcastAudio);
                        if (_core.ShutdownRequested) return false;
                        _audio.TrySetMinimumLatency(_core.MinimumAudioLatencyMilliseconds);
                        CommonCoreHostFunctions.MachineExecution.PublishOutputs(this, ref videoSequence,
                            static machine => machine._core.LatestVideoFrame,
                            static machine => machine._core.TryDequeueAudio(out var audio) ? audio : null,
                            static (machine, video) => machine.PublishVideoFrame(video),
                            publishAudio);

                        if (frameTimer is null)
                        {
                            nextFrame = CommonCoreHostFunctions.MachineExecution.WaitForNextFrame(nextFrame, _core.FramesPerSecond, TimeProvider.System, Thread.Sleep);
                        }
                        else
                        {
                            long frameTicks = (long)(Stopwatch.Frequency / Math.Clamp(_core.FramesPerSecond, 1, 1000));
                            nextFrame += frameTicks;
                            try { frameTimer.WaitUntil(nextFrame, cancellationToken); }
                            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return false; }
                            long now = Stopwatch.GetTimestamp();
                            if (now - nextFrame >= frameTicks) nextFrame = now;
                        }
                        return true;
                    },
                    () => !cancellationToken.IsCancellationRequested && !_core.ShutdownRequested, cancellationToken, 100);
            },
            error => () =>
            {
                error = _startErrorTranslator?.Invoke(error) ?? CommonCoreHostFunctions.Messages.Translate(error, EmulationMessageCategory.Machine, EmulationMessageCode.MachineStartFailed, new EmulationMachineMessageContext(Configuration.Model));
                if (_core.Diagnostics.Count > 0) error.Data[MachineConstants.Diagnostics] = string.Join(Environment.NewLine, _core.Diagnostics.TakeLast(100));
                _started?.TrySetException(error);
                FailPendingCommands(error);
                lock (_gate) State = EmulationMachineState.Faulted;
            },
            initialized => {
                if (initialized) TryReleaseInput();
                if (initialized)
                {
                    try { _core.Stop(); }
                    catch (Exception) { }
                }
                try { _audio.Stop(); }
                catch (Exception) { }
                FailPendingCommands(new OperationCanceledException());
                lock (_gate)
                    if (State != EmulationMachineState.Faulted) State = EmulationMachineState.Stopped;
            });
    }

    private void TryReleaseInput()
    {
        _lastPhysicalInput = EmulationInputSnapshot.Empty;
        _controllerPointerSwitchPressed = false;
        _controllerPointerMode = false;
        try { _core.SetInput(EmulationInputSnapshot.Empty); }
        catch (Exception) { }
    }

    private void FailPendingCommands(Exception error)
        => CommonCoreHostFunctions.MachineExecution.FailPendingCommands(_commands, error);

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            await CommonCoreHostFunctions.MachineExecution.DisposeMachineAsync(
                () => StopAsync(),
                () => { try { _stop?.Dispose(); } finally { _stop = null; } },
                () => _core.Dispose(),
                () => _audio.Dispose(),
                DeleteSessionDirectory).ConfigureAwait(false);
        }
        finally
        {
            ((IEmulationVideo)this).TrySetBorrowedFramePresenter(null);
            _disposed = true;
        }
    }

    private void DeleteSessionDirectory()
    {
        if (_deleteSession is not null) { _deleteSession(_sessionDirectory); return; }
        EmulationSdk.SessionDirectories.DeleteSessionDirectory(_sessionDirectory);
    }

    private void StartAudio()
    {
        ConfigureAudioEqualizer();
        _audio.TrySetMinimumLatency(_core.MinimumAudioLatencyMilliseconds);
        _audio.Start(_core.SampleRate);
    }
}
