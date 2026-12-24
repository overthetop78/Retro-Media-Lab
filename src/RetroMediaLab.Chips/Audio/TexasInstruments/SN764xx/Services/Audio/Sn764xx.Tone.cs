namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    private void UpdateTone(int i, uint clocks)
    {
        int offset = i * StereoChannelCount;
        int timestamp = _frequencyCounter[i];
        int polarity = _polarity[i];
        int increment = _frequencyIncrement[i];
        int left = _channelOutput[offset], right = _channelOutput[offset + 1];
        while ((uint)timestamp < clocks)
        {
            polarity = -polarity;
            AddDelta(timestamp, polarity * left, polarity * right);
            timestamp += increment;
        }
        _frequencyCounter[i] = timestamp;
        _polarity[i] = polarity;
    }
}
