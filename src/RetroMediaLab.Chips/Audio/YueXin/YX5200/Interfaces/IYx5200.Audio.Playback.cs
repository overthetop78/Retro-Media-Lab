using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

/// <summary>Owned by the caller that receives it; signed 16-bit interleaved PCM.</summary>
public interface IYx5200AudioPlayback : IDisposable
{
    int Channels { get; }
    int SampleRate { get; }
    /// <summary>Position in complete PCM frames, one sample per channel.</summary>
    ulong SamplePosition { get; }
    bool HasError { get; }
    /// <summary>Returns an interleaved sample count, a multiple of Channels, within destination; zero at end or error.</summary>
    int ReadSamples(Span<short> destination);
    /// <summary>Seeks to a complete PCM-frame position.</summary>
    void SeekSample(ulong position);
    // Return true only if the host can reproduce this hardware preset; no approximate fallback.
    bool TrySetEqualizer(Yx5200EqualizerPreset preset) => false;
}
