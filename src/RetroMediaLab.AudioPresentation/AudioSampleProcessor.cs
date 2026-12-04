using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.Audio.Processing;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Restitution des gains historiques par l'implémentation commune, sans état partagé.</summary>
public sealed class AudioSampleProcessor : IAudioSampleProcessing
{
    private readonly PcmGainProcessing _processing = new();
    public void WriteVolume(ref IAudioOutput? output, ref float volume, ReadOnlySpan<short> samples)
        => _processing.WriteVolume(ref output, ref volume, samples);
    public ReadOnlySpan<short> ApplyVolume(ReadOnlySpan<short> samples, float volume, ref short[] buffer)
        => _processing.ApplyVolume(samples, volume, ref buffer);
}
