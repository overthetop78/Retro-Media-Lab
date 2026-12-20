using static RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Constants.PsgConstants;

namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

internal sealed partial class Psg
{
    public void Write(uint clocks, uint data)
    {
        Synchronize(clocks);
        int index = (data & 0x80) != 0 ? _latch = (int)(data >> 4) & 7 : _latch;
        switch (index)
        {
            case 0:
            case 2:
            case 4:
                data = (data & 0x80) != 0
                    ? (uint)(_registers[index] & 0x3f0) | (data & 15)
                    : (uint)(_registers[index] & 15) | ((data & 0x3f) << 4);
                _frequencyIncrement[index >> 1] = data != 0 ? (int)data * _clockRatio : _zeroFrequencyIncrement;
                if (index == 4 && (_registers[6] & 3) == 3)
                    _frequencyIncrement[3] = _frequencyIncrement[2];
                break;
            case 6:
                data &= 7;
                int frequency = (int)data & 3;
                if (frequency == 3)
                {
                    _frequencyIncrement[3] = _frequencyIncrement[2];
                    _frequencyCounter[3] = _frequencyCounter[2];
                }
                else _frequencyIncrement[3] = (0x10 << frequency) * _clockRatio;
                if ((_noiseShiftValue & 1) != 0)
                {
                    _channelDelta[6] -= _channelOutput[6];
                    _channelDelta[7] -= _channelOutput[7];
                }
                _noiseShiftValue = 1 << _noiseShiftWidth;
                break;
            default:
            {
                int channel = index >> 1;
                int attenuation = (int)data & 15;
                _registers[index] = attenuation;
                SetVolume(channel, Volumes[attenuation], channel == 3 ? (_noiseShiftValue & 1) != 0 : _polarity[channel] > 0);
                return;
            }
        }
        _registers[index] = (int)data;
    }

}
