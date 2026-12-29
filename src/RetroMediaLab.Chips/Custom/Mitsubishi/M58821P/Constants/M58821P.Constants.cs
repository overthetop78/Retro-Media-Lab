namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;

/// <summary>Paramètres du modèle fonctionnel ; géométrie et temporisations ne sont pas un relevé du silicium.</summary>
internal static class M58821PConstants
{
    internal const int Width = 320, Height = 240, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate;
    internal const int FieldLeft = 32, FieldRight = 288, FieldTop = 16;
    internal const int Columns = 14, Rows = 6, BrickCount = Columns * Rows;
    internal const int BankLeft = 35, BankTop = 42, BrickWidth = 14, BrickHeight = 6, ColumnPitch = 18, RowPitch = 8;
    internal const int PaddleWidth = 24, PaddleHeight = 4, PaddleY = 218, BallWidth = 6, BallHeight = 4;
    internal const int FloorY = 230, ScoreLimit = 999, CompletionFrames = 60;
    // Cadence calibrée sur la démonstration matérielle liée par Before Mario, pas un compteur de centièmes.
    internal const int TimerUnitsPerSecond = 8;
    internal const int ToneSamples = SampleRate / 20, ToneAmplitude = 5000;
    internal const int WallTone = 440, PaddleTone = 660, BrickTone = 880, LostTone = 220;
    internal const uint Black = 0xff000000, White = 0xffeeeeee, Red = 0xffd53524,
        Orange = 0xffd79c18, Green = 0xff30c83c, Cyan = 0xff31b9c9, Purple = 0xffb84ed2;
}
