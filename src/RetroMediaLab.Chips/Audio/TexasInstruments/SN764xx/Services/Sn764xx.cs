using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Enums;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    public bool HighQuality { get; set; }
    /// <summary>Niveaux de mixage hôte non négatifs en pourcentage, appliqués par Configure sans modifier les registres émulés.</summary>
    public Span<int> ChannelVolumes => _channelVolumes;

    public Sn764xx(BandLimitedBuffer output, Sn764xxProfile type, int clockMultiplier = 1)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentOutOfRangeException.ThrowIfLessThan(clockMultiplier, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clockMultiplier, MaximumClockMultiplier);
        _clockRatio = checked(InputClockDivider * clockMultiplier);
        _maximumFrameTimestamp = (uint)(int.MaxValue - MaximumTonePeriod * _clockRatio);
        _output = output;
        if (type is not Sn764xxProfile.Discrete and not Sn764xxProfile.Integrated)
            throw new ArgumentOutOfRangeException(nameof(type));
        _type = type;
        Array.Fill(_channelAmplification, FullAmplification);
        _zeroFrequencyIncrement = (type == Sn764xxProfile.Discrete ? MaximumTonePeriod : 1) * _clockRatio;
        _noiseShiftWidth = type == Sn764xxProfile.Discrete ? DiscreteNoiseShiftBit : IntegratedNoiseShiftBit;
        _noiseTapDistance = type == Sn764xxProfile.Discrete ? DiscreteNoiseTapDistance : IntegratedNoiseTapDistance;
        Reset();
    }


    public void Reset()
    {
        Array.Clear(_registers);
        // Deterministic silent initialization, not a guaranteed discrete TI power-on state.
        for (int i = 0; i < ChannelCount; i++) _registers[i * RegistersPerChannel + 1] = AttenuationMask;
        Array.Clear(_frequencyCounter);
        Array.Clear(_channelDelta);
        Array.Clear(_channelOutput);
        for (int i = 0; i < ChannelCount; i++)
        {
            _frequencyIncrement[i] = i < ToneChannelCount ? _zeroFrequencyIncrement : FixedNoisePeriod * _clockRatio;
            _polarity[i] = -1;
        }
        _latch = ResetRegisterLatch;
        _noiseShiftValue = 1 << _noiseShiftWidth;
        _clocks = 0;
    }

}
