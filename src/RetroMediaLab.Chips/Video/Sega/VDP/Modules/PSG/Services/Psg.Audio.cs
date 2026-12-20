using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Constants.PsgConstants;

namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

internal sealed partial class Psg
{
    public void Configure(uint clocks, uint preamp, uint panning)
    {
        Synchronize(clocks);
        ReadOnlySpan<int> volumes = Volumes;
        for (int i = 0; i < 4; i++)
        {
            int level = (int)preamp * _channelVolumes[i] / 100;
            _channelAmplification[i * 2] = level * (int)(panning >> (i + 4) & 1);
            _channelAmplification[i * 2 + 1] = level * (int)(panning >> i & 1);
            SetVolume(i, volumes[_registers[i * 2 + 1]], i < 3 ? _polarity[i] > 0 : (_noiseShiftValue & 1) != 0);
        }
    }

    private void SetVolume(int channel, int volume, bool high)
    {
        int offset = channel * 2;
        int left = volume * _channelAmplification[offset] / 100;
        int right = volume * _channelAmplification[offset + 1] / 100;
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
