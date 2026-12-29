namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;

/// <summary>Géométrie et cadence fonctionnelles des modes supplémentaires du circuit.</summary>
/// <remarks>Le moteur conserve l'échelle et les temporisations de sa référence logicielle ; ce ne sont pas des mesures électriques.</remarks>
internal static class M5881xGamesConstants
{
    internal const int GateFirstRow = 2;
    internal const int GateLastRow = 3;
    internal const int PingFirstRow = 4;
    internal const int PingNetCount = 2;
    internal const int TargetStep = (int)M5881xConstants.SlowBallSpeed;
    internal const int TargetBlinkFrames = M5881xConstants.ScoreBlinkFrames;
    internal const int ShotMaximumAttempts = M5881xConstants.WinningScore;
}
