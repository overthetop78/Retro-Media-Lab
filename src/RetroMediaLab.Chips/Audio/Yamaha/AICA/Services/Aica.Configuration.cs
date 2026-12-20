namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed class AicaConfiguration
{
    internal bool DspEnabled { get; set; }
    internal AicaHostInputs? HostInputs { get; set; }
    internal AicaHostInputs Host => HostInputs
        ?? throw new InvalidOperationException(AicaHostConstants.MissingInputs);
}
