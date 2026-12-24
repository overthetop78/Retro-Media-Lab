using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    public void Configure(uint clocks, uint preamp, uint panning)
    {
        ReadOnlySpan<int> volumes = Volumes;
        Span<int> amplification = stackalloc int[StereoValueCount];
        for (int i = 0; i < ChannelCount; i++)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(_channelVolumes[i], nameof(ChannelVolumes));
            int level = checked((int)((long)preamp * _channelVolumes[i] / FullAmplification));
            _ = checked((int)((long)volumes[0] * level / FullAmplification));
            amplification[i * StereoChannelCount] = level * (int)(panning >> (i + PanningLeftShift) & 1);
            amplification[i * StereoChannelCount + 1] = level * (int)(panning >> i & 1);
        }
        Synchronize(clocks);
        amplification.CopyTo(_channelAmplification);
        for (int i = 0; i < ChannelCount; i++)
            SetVolume(i, volumes[_registers[i * RegistersPerChannel + 1]], i < ToneChannelCount ? _polarity[i] > 0 : (_noiseShiftValue & NoiseOutputBit) != 0);
    }

    private void SetVolume(int channel, int volume, bool high)
    {
        int offset = channel * StereoChannelCount;
        int left = (int)((long)volume * _channelAmplification[offset] / FullAmplification);
        int right = (int)((long)volume * _channelAmplification[offset + 1] / FullAmplification);
        if (high)
        {
            _channelDelta[offset] += left - _channelOutput[offset];
            _channelDelta[offset + 1] += right - _channelOutput[offset + 1];
        }
        _channelOutput[offset] = left;
        _channelOutput[offset + 1] = right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AddDelta(int timestamp, int left, int right)
    {
        if (HighQuality) _output.AddDelta((uint)timestamp, left, right);
        else _output.AddDeltaFast((uint)timestamp, left, right);
    }

}
