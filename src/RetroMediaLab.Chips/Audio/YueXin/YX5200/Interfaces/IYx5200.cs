using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

public interface IYx5200 : IDisposable
{
    void Initialize(int sampleRate);
    void Reset();
    void Write(uint data);
    int UartBaudRate { get; }
    bool HostTransmitOverflowed { get; }
    bool ClockTransmitBit();
    bool DacHighImpedance { get; }
    Yx5200PlaybackState PlaybackState { get; }
    Yx5200EqualizerPreset EqualizerPreset { get; }
    bool EqualizerAudioApplied { get; }
    bool BusyPinHigh { get; }
    bool AmplifierEnabled { get; }
    byte AmplifierGain { get; }
    void Update(int outputSamples);
    void SetAdKeyResistance(int input, int? resistanceOhms, bool longPress = false);
    void PressInfraredKey(Yx5200InfraredKey key, bool longPress = false);
    int ContextSize { get; }
    int SaveContext(Span<byte> state);
    int LoadContext(ReadOnlySpan<byte> state);
}
