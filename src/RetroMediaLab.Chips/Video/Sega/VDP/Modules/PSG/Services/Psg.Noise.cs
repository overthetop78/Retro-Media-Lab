namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

internal sealed partial class Psg
{
    private void UpdateNoise(uint clocks)
    {
        int timestamp = _frequencyCounter[3];
        int polarity = _polarity[3];
        int tapDistance = _noiseBitMask == 3 ? 1 : 3;
        int shift = _noiseShiftValue;
        while ((uint)timestamp < clocks)
        {
            polarity = -polarity;
            if (polarity > 0)
            {
                int output = shift & 1;
                shift = (shift >> 1) | (((_registers[6] & 4) != 0 ? ((shift ^ (shift >> tapDistance)) & 1) : output) << _noiseShiftWidth);
                output = (shift & 1) - output;
                AddDelta(timestamp, output * _channelOutput[6], output * _channelOutput[7]);
            }
            timestamp += _frequencyIncrement[3];
        }
        _noiseShiftValue = shift;
        _frequencyCounter[3] = timestamp;
        _polarity[3] = polarity;
    }
}
