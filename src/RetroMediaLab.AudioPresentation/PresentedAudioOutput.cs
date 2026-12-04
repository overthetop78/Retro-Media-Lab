using System.Numerics;
using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Sortie de restitution fournie par l'hôte à Emulation, indépendante des modules.</summary>
/// <remarks>Le périphérique reçu est emprunté sauf si ownsOutput vaut true.</remarks>
public sealed class PresentedAudioOutput(IAudioOutput output, bool ownsOutput = false)
    : IAudioPresentationOutput, IMultichannelAudioOutput
{
    private readonly AudioEqualizerProcessor _equalizer = new();
    private Func<AudioPresentationSettings>? _settingsSource;
    public PresentedAudioOutput(IAudioOutput output, bool ownsOutput, Func<AudioPresentationSettings> settingsSource)
        : this(output, ownsOutput)
    {
        ArgumentNullException.ThrowIfNull(settingsSource);
        _settingsSource = settingsSource;
    }
    private AudioPresentationSettings CurrentSettings => _settingsSource?.Invoke() ?? _settings;
    private AudioPresentationSettings _settings = new();
    private EmulationAudioChannelLayout _layout;
    private bool _disposed;
    private short[] _monoBuffer = [];

    public bool HasActiveEqualizer => CurrentSettings.Equalizer is not null;
    public void Configure(AudioPresentationSettings settings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _settingsSource = null;
    }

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
        // Les réglages de l'hôte priment sur les gains historiques du module.
        // Le mono déjà demandé par la machine reste appliqué après écrêtage.
        var settings = CurrentSettings;
        var selected = settings.Equalizer ?? (settings.UseModuleEqualizer ? equalizer : null);
        if (selected is not null && equalizer?.MixStereoToMono == true && !selected.MixStereoToMono)
            selected = selected with { MixStereoToMono = true };
        _equalizer.Configure(selected);
        if (selected is null && equalizer?.MixStereoToMono == true)
        {
            if (channelLayout != EmulationAudioChannelLayout.Stereo || samples.Length % 2 != 0)
                throw new ArgumentException("Stereo frames are required for mono mixing.", nameof(channelLayout));
            if (_monoBuffer.Length < samples.Length) _monoBuffer = GC.AllocateUninitializedArray<short>(samples.Length);
            for (int i = 0; i < samples.Length; i += 2)
                _monoBuffer[i] = _monoBuffer[i + 1] = (short)((samples[i] + samples[i + 1]) / 2);
            return _monoBuffer.AsSpan(0, samples.Length);
        }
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
