namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants;

/// <summary>Paramètres du modèle fonctionnel ; géométrie et vitesses de représentation non calibrées sur le silicium.</summary>
internal static class M58820PConstants
{
    internal const int Width = 320;
    internal const int Height = 240;
    internal const int FrameRate = 60;
    internal const int SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate;
    internal const int RaceSeconds = 64;
    internal const int RaceFrames = RaceSeconds * FrameRate;
    internal const int CarWidth = 10;
    internal const int CarHeight = 16;
    internal const int CarY = 212;
    internal const int Border = 24;
    internal const int SingleNarrowRight = 156;
    internal const int FixedShift = 8;
    internal const int FixedOne = 1 << FixedShift;
    internal const int SlowStep = 192;
    internal const int MediumStep = 320;
    internal const int FastStep = 512;
    internal const int CrashFrames = FrameRate;
    internal const int EnemySpacing = 112;
    internal const int ScoreModulo = 100;
    internal const int MotorFrequency = 80;
    internal const int GearFrequencyStep = 40;
    internal const int MotorAmplitude = 1400;
    internal const int CrashAmplitude = 5000;
    internal const int EndToneFrames = FrameRate;
    internal const int EndFrequency = 660;
}
