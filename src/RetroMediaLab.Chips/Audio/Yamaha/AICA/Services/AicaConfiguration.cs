namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static class AicaConfiguration
{
    internal static bool DspEnabled { get; set; }
    internal static AicaHostInputs? HostInputs { get; set; }
    internal static AicaHostInputs Host => HostInputs
        ?? throw new InvalidOperationException(AicaHostConstants.MissingInputs);
}
