using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    private int FixedNoisePeriod() => 1 << (Sn76489AConstants.FixedNoisePeriodShift
        + (_noise & Sn76489AConstants.NoiseRateMask));

    private void UpdateNoisePeriod() => _noisePeriod = (_noise & Sn76489AConstants.NoiseRateMask) == Sn76489AConstants.NoiseToneRate
        ? Sn76489AConstants.ToneNoisePeriodMultiplier * Period(Sn76489AConstants.ToneChannels - 1)
        : FixedNoisePeriod();
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ClockNoise()
    {
        var feedback = (_shift & Sn76489AConstants.NoiseFeedbackTap) != 0;
        if ((_noise & Sn76489AConstants.WhiteNoiseFlag) != 0)
            feedback ^= (_shift & Sn76489AConstants.WhiteNoiseFeedbackTap) != 0;
        int previousShift = _shift;
        _shift = (_shift >> 1) | (feedback ? Sn76489AConstants.NoiseSeed : 0);
        _counts[Sn76489AConstants.NoiseChannel] = _noisePeriod;
        return ((previousShift ^ _shift) & Sn76489AConstants.NoiseOutputBit) != 0;
    }
}
