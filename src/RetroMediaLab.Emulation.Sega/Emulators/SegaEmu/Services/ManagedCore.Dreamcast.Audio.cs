namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private int _dreamcastAudioSamples;

    private void CollectDreamcastAudio(ReadOnlySpan<short> samples)
    {
        int sampleCount = Math.Min(samples.Length, _samples.Length - _dreamcastAudioSamples);
        samples[..sampleCount].CopyTo(_samples.AsSpan(_dreamcastAudioSamples));
        _dreamcastAudioSamples += sampleCount;
    }
}
