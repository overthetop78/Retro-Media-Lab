using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.AudioPresentation.Filters;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Traitement de sortie possédé par une session, sans périphérique ni thread.</summary>
/// <remarks>Le résultat est emprunté jusqu'au prochain Process. Les échantillons d'entrée restent intacts.</remarks>
public sealed class AudioEqualizerProcessor
{
    private AudioEqualizerSettings? _settings;
    private ThreeBandEqualizer[] _filters = [];
    private short[] _buffer = [];
    private int _sampleRate;

    public void Configure(AudioEqualizerSettings? settings)
    {
        if (_settings == settings) return;
        _settings = settings;
        Reset();
    }

    /// <summary>Oublie l'historique lors d'une réinitialisation ou d'un changement de format.</summary>
    public void Reset() => _sampleRate = 0;

    public ReadOnlySpan<short> Process(ReadOnlySpan<short> samples, int sampleRate, int channels)
    {
        if (_settings is not { } settings) return samples;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        if (samples.Length % channels != 0) throw new ArgumentException("Incomplete audio frame.", nameof(samples));
        if (settings.MixStereoToMono && channels != 2)
            throw new ArgumentException("Stereo channels are required for mono mixing.", nameof(channels));
        if (_sampleRate != sampleRate || _filters.Length != channels)
        {
            if (_filters.Length != channels) _filters = new ThreeBandEqualizer[channels];
            for (int channel = 0; channel < channels; channel++)
            {
                _filters[channel].Initialize(settings.LowFrequency, settings.HighFrequency, sampleRate);
                _filters[channel].LowGain = settings.LowGain / 100.0;
                _filters[channel].MidGain = settings.MidGain / 100.0;
                _filters[channel].HighGain = settings.HighGain / 100.0;
            }
            _sampleRate = sampleRate;
        }
        if (_buffer.Length < samples.Length) _buffer = GC.AllocateUninitializedArray<short>(samples.Length);
        for (int frame = 0; frame < samples.Length; frame += channels)
        {
            for (int channel = 0; channel < channels; channel++)
                _buffer[frame + channel] = (short)Math.Clamp(
                    (int)_filters[channel].Process(samples[frame + channel]), short.MinValue, short.MaxValue);
            if (settings.MixStereoToMono)
                _buffer[frame] = _buffer[frame + 1] = (short)((_buffer[frame] + _buffer[frame + 1]) / 2);
        }
        return _buffer.AsSpan(0, samples.Length);
    }
}
