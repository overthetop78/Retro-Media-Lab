namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    private void UpdateNoise(uint clocks)
    {
        int timestamp = _frequencyCounter[NoiseChannelIndex];
        int polarity = _polarity[NoiseChannelIndex];
        int shift = _noiseShiftValue;
        while ((uint)timestamp < clocks)
        {
            polarity = -polarity;
            if (polarity > 0)
            {
                int output = shift & 1;
                shift = (shift >> 1) | (((_registers[NoiseControlRegisterIndex] & WhiteNoiseModeBit) != 0 ? ((shift ^ (shift >> _noiseTapDistance)) & 1) : output) << _noiseShiftWidth);
                output = (shift & 1) - output;
                AddDelta(timestamp, output * _channelOutput[NoiseChannelIndex * StereoChannelCount], output * _channelOutput[NoiseChannelIndex * StereoChannelCount + 1]);
            }
            timestamp += _frequencyIncrement[NoiseChannelIndex];
        }
        _noiseShiftValue = shift;
        _frequencyCounter[NoiseChannelIndex] = timestamp;
        _polarity[NoiseChannelIndex] = polarity;
    }
}
