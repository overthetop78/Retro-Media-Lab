using System.Numerics;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Sortie de restitution fournie par l'hôte à Emulation, indépendante des modules.</summary>
/// <remarks>Le périphérique reçu est emprunté sauf si ownsOutput vaut true.</remarks>
public sealed class PresentedAudioOutput(IAudioOutput output, bool ownsOutput = false)
    : IAudioProcessingOutput, IMultichannelAudioOutput
{
    private readonly AudioEqualizerProcessor _equalizer = new();
    private EmulationAudioChannelLayout _layout;
    private bool _disposed;

    public AudioOutputBufferStatus? BufferStatus => output.BufferStatus;
    public bool TrySetMinimumLatency(int latencyMilliseconds) => output.TrySetMinimumLatency(latencyMilliseconds);
    public void Start(int sampleRate) => Start(sampleRate, EmulationAudioChannelLayout.Stereo);
    public void Start(int sampleRate, EmulationAudioChannelLayout channelLayout)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (output is IMultichannelAudioOutput multichannel) multichannel.Start(sampleRate, channelLayout);
        else if (channelLayout == EmulationAudioChannelLayout.Stereo) output.Start(sampleRate);
        else throw new NotSupportedException(nameof(IMultichannelAudioOutput));
    }

    public ReadOnlySpan<short> ProcessSamples(ReadOnlySpan<short> samples, int sampleRate,
        EmulationAudioChannelLayout channelLayout, AudioEqualizerSettings? equalizer)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_layout != channelLayout) { _equalizer.Reset(); _layout = channelLayout; }
        _equalizer.Configure(equalizer);
        return _equalizer.Process(samples, sampleRate, BitOperations.PopCount((uint)channelLayout));
    }

    public void ResetProcessing() => _equalizer.Reset();
    public void Write(ReadOnlySpan<short> interleavedSamples) => output.Write(interleavedSamples);
    public void Flush() => output.Flush();
    public void Stop() => output.Stop();
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (!ownsOutput) return;
        try { output.Stop(); }
        finally { output.Dispose(); }
    }
}
