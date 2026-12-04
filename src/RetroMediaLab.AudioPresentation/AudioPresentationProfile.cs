using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Restitution settings owned by one machine configuration or media reader.</summary>
public sealed record AudioPresentationProfile(bool EqualizerEnabled = false, int LowGain = 100, int MidGain = 100, int HighGain = 100)
{
    public AudioPresentationProfile Normalize() => this with
    {
        LowGain = Math.Clamp(LowGain, 0, 200),
        MidGain = Math.Clamp(MidGain, 0, 200),
        HighGain = Math.Clamp(HighGain, 0, 200)
    };
    public AudioPresentationSettings ToSettings() => new(EqualizerEnabled
        ? new AudioEqualizerSettings(LowGain, MidGain, HighGain) : null) { UseModuleEqualizer = false };
}
