namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Normalisation proche du quart de l'amplitude PCM par voie. La somme reste entière ;
    /// le propriétaire applique le couplage et la saturation finale (quatre maxima arrondis valent 32768).</summary>
    private static readonly IReadOnlyList<int> AmplitudeTable = Array.AsReadOnly(
        Enumerable.Range(0, AttenuationSteps)
            .Select(value => value == SilentAttenuation ? 0
                : (int)Math.Round((double)short.MaxValue / ChannelCount
                    * Math.Pow(10, -value / DecibelAmplitudeDivisor)))
            .ToArray());
}
