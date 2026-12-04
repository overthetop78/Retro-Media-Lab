using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.AudioPresentation;

/// <summary>Calculs de gain historiques, sans état partagé ni dépendance à un moteur.</summary>
public sealed class AudioSampleProcessor : IAudioSampleProcessing
{
    public void WriteVolume(ref IAudioOutput? output, ref float volume, ReadOnlySpan<short> samples)
    {
        if (output is null) return;
        if (volume >= 1f)
        {
            output.Write(samples);
            return;
        }

        var scaled = new short[samples.Length];
        for (var index = 0; index < samples.Length; index++)
            scaled[index] = (short)Math.Clamp(samples[index] * volume, short.MinValue, short.MaxValue);
        output.Write(scaled);
    }

    public ReadOnlySpan<short> ApplyVolume(ReadOnlySpan<short> samples, float volume, ref short[] buffer)
    {
        if (volume >= 1f) return samples;
        if (buffer.Length < samples.Length) buffer = GC.AllocateUninitializedArray<short>(samples.Length);
        for (var index = 0; index < samples.Length; index++)
            buffer[index] = (short)Math.Clamp((int)MathF.Round(samples[index] * volume),
                short.MinValue, short.MaxValue);
        return buffer.AsSpan(0, samples.Length);
    }
}
