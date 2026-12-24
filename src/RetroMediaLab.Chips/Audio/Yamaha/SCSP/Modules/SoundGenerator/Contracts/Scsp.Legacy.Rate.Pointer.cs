namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    // Une table absente représente un incrément nul, quel que soit l’index de taux.
    private readonly record struct LegacyRatePointer(int[]? Table, int Offset);
}
