namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private delegate void Scsp2AudioGenerator(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right);
}
