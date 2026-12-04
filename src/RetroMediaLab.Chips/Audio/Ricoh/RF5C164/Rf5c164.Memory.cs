namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    public Memory<byte> WaveRam => pcm.ram;

    /// <summary>Copies into the selected 4 KiB wave-RAM window, wrapping at its boundary.</summary>
    public void WriteWaveRam(int offset, ReadOnlySpan<byte> samples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(offset, 0x1000);
        while (!samples.IsEmpty)
        {
            int count = Math.Min(0x1000 - offset, samples.Length);
            samples[..count].CopyTo(pcm.ram.AsSpan(pcm.BankOffset + offset, count));
            samples = samples[count..];
            offset = (offset + count) & 0xfff;
        }
    }
}
