using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Constants;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Résout le diviseur TI ; fréquence du ton = horloge / (32 × période).</summary>
    private int Period(int channel) => _periods[channel] == 0 ? Sn76489AConstants.ZeroPeriod : _periods[channel];

}
