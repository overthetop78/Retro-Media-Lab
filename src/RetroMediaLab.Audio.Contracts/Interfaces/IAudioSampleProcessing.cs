using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Audio.Contracts;

/// <summary>Transformations PCM de restitution fournies explicitement par l'hôte.</summary>
public interface IAudioSampleProcessing
{
    ReadOnlySpan<short> ApplyVolume(ReadOnlySpan<short> samples, float volume, ref short[] buffer);
    void WriteVolume(ref IAudioOutput? output, ref float volume, ReadOnlySpan<short> samples);
}
