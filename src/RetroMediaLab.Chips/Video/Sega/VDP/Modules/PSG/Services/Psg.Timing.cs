using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

internal sealed partial class Psg
{
    public void EndFrame(uint clocks)
    {
        Synchronize(clocks);
        _clocks = unchecked(_clocks - (int)clocks);
        for (int i = 0; i < 4; i++) _frequencyCounter[i] = unchecked(_frequencyCounter[i] - (int)clocks);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Synchronize(uint clocks)
    {
        if (clocks <= (uint)_clocks) return;
        Update(clocks);
        _clocks = unchecked(_clocks + (int)((clocks - (uint)_clocks + _clockRatio - 1) / _clockRatio) * _clockRatio);
    }

    private void Update(uint clocks)
    {
        for (int i = 0; i < 4; i++)
        {
            int offset = i * 2;
            if ((_channelDelta[offset] | _channelDelta[offset + 1]) != 0)
            {
                AddDelta(_clocks, _channelDelta[offset], _channelDelta[offset + 1]);
                _channelDelta[offset] = _channelDelta[offset + 1] = 0;
            }
            if ((uint)_frequencyCounter[i] >= clocks) continue;
            if (i < 3) UpdateTone(i, clocks);
            else UpdateNoise(clocks);
        }
    }

}
