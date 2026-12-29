namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;

/// <summary>Paramètres fonctionnels des bips, estimés d'après les effets de la référence logicielle.</summary>
/// <remarks>Fréquences et durées arrondies ; elles ne constituent pas une mesure du silicium.</remarks>
internal static class M5881xAudioConstants
{
    internal const int WallFrequency = 246;
    internal const int PaddleFrequency = 490;
    internal const int ScoreFrequency = 490;
    internal const int WallSamples = M5881xConstants.SampleRate * 64 / 1000;
    internal const int PaddleSamples = M5881xConstants.SampleRate * 70 / 1000;
    internal const int ScoreSamples = M5881xConstants.SampleRate * 161 / 1000;
    internal const int CollisionAmplitude = 1200;
    internal const int ScoreAmplitude = 2300;
}
