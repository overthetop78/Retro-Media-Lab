using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Résout le diviseur TI ; fréquence du ton = horloge / (32 × période).</summary>
    private int Period(int channel) => _periods[channel] == 0 ? Sn76489AConstants.ZeroPeriod : _periods[channel];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ClockTones()
    {
        if (_counts[0] <= 0)
        {
            _levels[0] = !_levels[0];
            _counts[0] = Period(0);
        }
        if (_counts[1] <= 0)
        {
            _levels[1] = !_levels[1];
            _counts[1] = Period(1);
        }
        if (_counts[2] <= 0)
        {
            _levels[2] = !_levels[2];
            _counts[2] = Period(2);
        }
    }
}
