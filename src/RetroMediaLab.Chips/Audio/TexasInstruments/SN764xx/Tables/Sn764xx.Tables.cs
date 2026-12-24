namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    private static ReadOnlySpan<int> Volumes =>
    [
        NominalVoiceAmplitude, (int)(NominalVoiceAmplitude * 0.794328234), (int)(NominalVoiceAmplitude * 0.630957344), (int)(NominalVoiceAmplitude * 0.501187233),
        (int)(NominalVoiceAmplitude * 0.398107170), (int)(NominalVoiceAmplitude * 0.316227766), (int)(NominalVoiceAmplitude * 0.251188643), (int)(NominalVoiceAmplitude * 0.199526231),
        (int)(NominalVoiceAmplitude * 0.158489319), (int)(NominalVoiceAmplitude * 0.125892541), (int)(NominalVoiceAmplitude * 0.1), (int)(NominalVoiceAmplitude * 0.079432823),
        (int)(NominalVoiceAmplitude * 0.063095734), (int)(NominalVoiceAmplitude * 0.050118723), (int)(NominalVoiceAmplitude * 0.039810717), 0
    ];
}
