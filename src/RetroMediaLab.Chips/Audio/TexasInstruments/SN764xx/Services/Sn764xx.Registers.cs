
namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    /// <summary>Écrit un registre après synthèse du préfixe daté dans les unités de la frame courante.</summary>
    /// <remarks>Les dates hors plage de représentation des prochains événements sont refusées avant progression.</remarks>
    public void Write(uint clocks, uint data)
    {
        Synchronize(clocks);
        int index = (data & LatchDataFlag) != 0 ? _latch = (int)(data >> LatchRegisterShift) & RegisterSelectMask : _latch;
        switch (index)
        {
            case FirstToneRegisterIndex:
            case SecondToneRegisterIndex:
            case LastToneRegisterIndex:
                data = (data & LatchDataFlag) != 0
                    ? (uint)(_registers[index] & ToneHighPeriodMask) | (data & ToneLowDataMask)
                    : (uint)(_registers[index] & ToneLowDataMask) | ((data & ToneHighDataMask) << ToneDataShift);
                _frequencyIncrement[index >> RegisterChannelShift] = data != 0 ? (int)data * _clockRatio : _zeroFrequencyIncrement;
                if (index == LastToneRegisterIndex && (_registers[NoiseControlRegisterIndex] & NoiseRateMask) == ToneLinkedNoiseRate)
                    _frequencyIncrement[NoiseChannelIndex] = _frequencyIncrement[LastToneChannelIndex];
                break;
            case NoiseControlRegisterIndex:
                data &= NoiseControlMask;
                int frequency = (int)data & NoiseRateMask;
                if (frequency == ToneLinkedNoiseRate)
                {
                    _frequencyIncrement[NoiseChannelIndex] = _frequencyIncrement[LastToneChannelIndex];
                    _frequencyCounter[NoiseChannelIndex] = _frequencyCounter[LastToneChannelIndex];
                }
                else _frequencyIncrement[NoiseChannelIndex] = (FixedNoisePeriod << frequency) * _clockRatio;
                if ((_noiseShiftValue & NoiseOutputBit) != 0)
                {
                    _channelDelta[NoiseChannelIndex * StereoChannelCount] -= _channelOutput[NoiseChannelIndex * StereoChannelCount];
                    _channelDelta[NoiseChannelIndex * StereoChannelCount + 1] -= _channelOutput[NoiseChannelIndex * StereoChannelCount + 1];
                }
                _noiseShiftValue = 1 << _noiseShiftWidth;
                break;
            default:
            {
                int channel = index >> RegisterChannelShift;
                int attenuation = (int)data & AttenuationMask;
                _registers[index] = attenuation;
                SetVolume(channel, Volumes[attenuation], channel == NoiseChannelIndex ? (_noiseShiftValue & NoiseOutputBit) != 0 : _polarity[channel] > 0);
                return;
            }
        }
        _registers[index] = (int)data;
    }

}
