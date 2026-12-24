using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    private int FixedNoisePeriod() => 1 << (FixedNoisePeriodShift
        + (_noise & NoiseRateMask));

    private void UpdateNoisePeriod() => _noisePeriod = (_noise & NoiseRateMask) == NoiseToneRate
        ? ToneNoisePeriodMultiplier * Period(ToneChannels - 1)
        : FixedNoisePeriod();
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ClockNoise()
    {
        var feedback = (_shift & NoiseFeedbackTap) != 0;
        if ((_noise & WhiteNoiseFlag) != 0)
            feedback ^= (_shift & WhiteNoiseFeedbackTap) != 0;
        int previousShift = _shift;
        _shift = (_shift >> 1) | (feedback ? NoiseSeed : 0);
        _counts[NoiseChannel] = _noisePeriod;
        return ((previousShift ^ _shift) & NoiseOutputBit) != 0;
    }
}
