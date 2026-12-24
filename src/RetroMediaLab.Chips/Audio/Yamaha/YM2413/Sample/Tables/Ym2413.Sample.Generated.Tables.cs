namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private static readonly int[] TotalLevelTable = new int[TotalLevelTableLength];
        private static readonly uint[] SineWaveformTable = new uint[WaveformLength * WaveformCount];
    }
}
