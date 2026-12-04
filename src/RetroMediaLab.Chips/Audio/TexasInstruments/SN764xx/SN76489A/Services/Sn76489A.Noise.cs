using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Constants;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    private int FixedNoisePeriod() => 1 << (Sn76489AConstants.FixedNoisePeriodShift
        + (_noise & Sn76489AConstants.NoiseRateMask));

    private void UpdateNoisePeriod() => _noisePeriod = (_noise & Sn76489AConstants.NoiseRateMask) == Sn76489AConstants.NoiseToneRate
        ? Sn76489AConstants.ToneNoisePeriodMultiplier * Period(Sn76489AConstants.ToneChannels - 1)
        : FixedNoisePeriod();
}
