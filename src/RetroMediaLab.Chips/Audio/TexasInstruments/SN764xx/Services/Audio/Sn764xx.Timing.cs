using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    /// <summary>Termine la frame et conserve les phases dans les horodatages relatifs de la suivante.</summary>
    /// <remarks>Une date doit laisser représentable le prochain événement, compte tenu du ratio de clocks de cette instance.</remarks>
    public void EndFrame(uint clocks)
    {
        Synchronize(clocks);
        _clocks = unchecked(_clocks - (int)clocks);
        for (int i = 0; i < ChannelCount; i++) _frequencyCounter[i] = unchecked(_frequencyCounter[i] - (int)clocks);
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
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clocks, _maximumFrameTimestamp);
        for (int i = 0; i < ChannelCount; i++)
        {
            int offset = i * StereoChannelCount;
            if ((_channelDelta[offset] | _channelDelta[offset + 1]) != 0)
            {
                AddDelta(_clocks, _channelDelta[offset], _channelDelta[offset + 1]);
                _channelDelta[offset] = _channelDelta[offset + 1] = 0;
            }
            if ((uint)_frequencyCounter[i] >= clocks) continue;
            if (i < ToneChannelCount) UpdateTone(i, clocks);
            else UpdateNoise(clocks);
        }
    }

}
