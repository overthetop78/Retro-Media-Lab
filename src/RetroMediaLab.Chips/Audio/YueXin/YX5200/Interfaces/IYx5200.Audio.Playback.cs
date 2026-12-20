using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

public interface IYx5200AudioPlayback : IDisposable
{
    int Channels { get; }
    int SampleRate { get; }
    ulong SamplePosition { get; }
    bool HasError { get; }
    int ReadSamples(Span<short> destination);
    void SeekSample(ulong position);
    // Return true only if the host can reproduce this hardware preset; no approximate fallback.
    bool TrySetEqualizer(Yx5200EqualizerPreset preset) => false;
}
