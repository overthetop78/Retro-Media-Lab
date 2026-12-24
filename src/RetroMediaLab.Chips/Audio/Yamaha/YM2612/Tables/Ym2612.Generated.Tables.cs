namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static readonly int[] TotalLevelTable = new int[TotalLevelTableLength];
    private static readonly uint[] SineWaveformTable = new uint[WaveformLength];
    private static readonly int[] LfoPhaseTable = new int[LfoLookupLength];
    private static readonly int[] DetuneTable = CreateDetuneTable();
}
