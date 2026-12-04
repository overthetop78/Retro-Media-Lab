using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Constants;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Somme instantanée, sans duplication stéréo ni application du volume de l'hôte.</summary>
    public int Output => _output;
    public Action<int>? OutputChanged { get; set; }

    private void UpdateOutput()
    {
        // Les gains ne changent qu'à l'écriture : aucun indexeur de collection ni calcul de dB dans Tick.
        var output = (_levels[0] ? _amplitudes[0] : 0)
            + (_levels[1] ? _amplitudes[1] : 0)
            + (_levels[2] ? _amplitudes[2] : 0)
            + ((_shift & Sn76489AConstants.NoiseOutputBit) != 0 ? _amplitudes[Sn76489AConstants.NoiseChannel] : 0);
        if (_output == output) return;
        _output = output;
        bool wasPublishing = _publishing;
        _publishing = true;
        try { OutputChanged?.Invoke(output); }
        finally { _publishing = wasPublishing; }
    }

}
