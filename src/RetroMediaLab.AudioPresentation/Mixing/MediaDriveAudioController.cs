using System.Diagnostics;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.AudioPresentation.MechanicalSounds.Functions;
using C = RetroMediaLab.AudioPresentation.Mixing.MediaDriveAudioConstants;

namespace RetroMediaLab.AudioPresentation.Mixing;

/// <summary>Mélange les lecteurs des outils avec la sortie existante ; les mécaniques restent empruntées.</summary>
public sealed class MediaDriveAudioController : IDisposable
{
    private readonly object _gate = new();
    private readonly IMechanicalAudioEventSource[] _sources;
    private readonly Action<Exception, string> _writeError;
    private readonly Func<IMultichannelAudioOutput> _createOutput;
    private readonly HashSet<IMediaDriveMechanics> _active = [];
    private readonly CancellationTokenSource _shutdown = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private Task? _worker;
    private bool _disposed;

    /// <summary>Relie le service média sans ouvrir de périphérique avant la première activité.</summary>
    public MediaDriveAudioController(IEnumerable<IMechanicalAudioEventSource> sources, Action<Exception, string> writeError,
        Func<IMultichannelAudioOutput> createOutput)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(writeError);
        ArgumentNullException.ThrowIfNull(createOutput);
        _sources = sources.Distinct().ToArray();
        if (_sources.Any(source => source is null)) throw new ArgumentException("An audio event source cannot be null.", nameof(sources));
        _writeError = writeError;
        _createOutput = createOutput;
        foreach (var source in _sources) source.AudioAvailable += OnAudioAvailable;
    }

    private void OnAudioAvailable(IMediaDriveMechanics drive)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _active.Add(drive);
            _worker ??= Task.Run(PumpAsync);
            if (_wake.CurrentCount == 0) _wake.Release();
        }
    }

    private async Task PumpAsync()
    {
        var cancellationToken = _shutdown.Token;
        try
        {
            while (true)
            {
                await _wake.WaitAsync(cancellationToken).ConfigureAwait(false);
                lock (_gate) if (_active.Count == 0) continue;
                try { await RenderBurstAsync(cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception error)
                {
                    lock (_gate) _active.Clear();
                    _writeError(error, nameof(MediaDriveAudioController));
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    private async Task RenderBurstAsync(CancellationToken cancellationToken)
    {
        IMultichannelAudioOutput? output = null;
        try
        {
            output = _createOutput();
            output.Start(C.SampleRate, EmulationAudioChannelLayout.Mono);
            var nextWrite = Stopwatch.GetTimestamp();
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IMediaDriveMechanics[] drives;
                lock (_gate) drives = _active.ToArray();
                if (drives.Length == 0) break;
                var bufferStatus = output.BufferStatus;
                var measuredBuffer = bufferStatus is { IsActive: true };
                if (bufferStatus is { IsActive: true, BufferedFrames: >= C.TargetBufferedFrames })
                {
                    await Task.Delay(C.RefillMilliseconds, cancellationToken).ConfigureAwait(false);
                    continue;
                }
                var mixed = new double[C.FramesPerChunk];
                foreach (var drive in drives)
                {
                    try
                    {
                        var samples = drive.RenderAudio(C.SampleRate, C.FramesPerChunk);
                        for (var index = 0; index < samples.Length; index++) mixed[index] += samples[index];
                    }
                    catch (Exception error)
                    {
                        lock (_gate) _active.Remove(drive);
                        _writeError(error, nameof(MediaDriveAudioController));
                    }
                }
                output.Write(MechanicalSoundFunctions.ProtectMix(mixed));
                if (!measuredBuffer)
                {
                    nextWrite += Stopwatch.Frequency * C.ChunkMilliseconds / (long)TimeSpan.MillisecondsPerSecond;
                    var remaining = (nextWrite - Stopwatch.GetTimestamp()) * TimeSpan.MillisecondsPerSecond / Stopwatch.Frequency;
                    if (remaining > 0) await Task.Delay(TimeSpan.FromMilliseconds(remaining), cancellationToken).ConfigureAwait(false);
                    else nextWrite = Stopwatch.GetTimestamp();
                }
                lock (_gate)
                    foreach (var drive in _active.Where(drive => !drive.HasPendingAudio).ToArray()) _active.Remove(drive);
            }
            var draining = Stopwatch.GetTimestamp();
            while (output.BufferStatus is { IsActive: true, BufferedFrames: > 0 }
                && Stopwatch.GetElapsedTime(draining).TotalMilliseconds < C.MaximumDrainMilliseconds)
                await Task.Delay(C.ChunkMilliseconds, cancellationToken).ConfigureAwait(false);
        }
        finally { output?.Dispose(); }
    }

    /// <summary>Détache les notifications, annule et attend la tâche avant de libérer ses ressources.</summary>
    public void Dispose()
    {
        Task? worker;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var source in _sources) source.AudioAvailable -= OnAudioAvailable;
            worker = _worker;
        }
        try
        {
            try { _shutdown.Cancel(); }
            finally { worker?.GetAwaiter().GetResult(); }
        }
        finally
        {
            try { _shutdown.Dispose(); }
            finally
            {
                _wake.Dispose();
                lock (_gate) _active.Clear();
            }
        }
    }
}
