namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    public Memory<byte> WaveRam => _state.Ram;

    /// <summary>Copies into the selected 4 KiB wave-RAM window, wrapping at its boundary.</summary>
    public void WriteWaveRam(int offset, ReadOnlySpan<byte> samples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(offset, WaveBankSize);
        while (!samples.IsEmpty)
        {
            int count = Math.Min(WaveBankSize - offset, samples.Length);
            samples[..count].CopyTo(_state.Ram.AsSpan(_state.BankOffset + offset, count));
            samples = samples[count..];
            offset = (offset + count) & WaveBankMask;
        }
    }
}
